import { HttpErrorResponse } from '@angular/common/http';

/**
 * The API answers failures two different ways, and the UI has to read both.
 *
 * - ExceptionHandlingMiddleware writes RFC 7807 problem+json with title, detail
 *   and a traceId extension.
 * - FluentValidation's auto-validation is caught by MVC before that middleware
 *   runs, so a 400 comes back as ValidationProblemDetails with a field-keyed
 *   `errors` map and no traceId.
 */
export interface ApiError {
  status: number;
  title: string;
  detail: string;
  traceId?: string;
  /** Field name -> messages, for 400s raised by a validator. */
  fieldErrors?: Record<string, string[]>;
}

const NETWORK_FAILURE: ApiError = {
  status: 0,
  title: 'Cannot reach the API',
  detail:
    'The request never got a response. Check that the API is running on ' +
    'http://localhost:5176 and reload.',
};

export function toApiError(error: unknown): ApiError {
  if (!(error instanceof HttpErrorResponse)) {
    return {
      status: 0,
      title: 'Unexpected error',
      detail: error instanceof Error ? error.message : String(error),
    };
  }

  // status 0 is the browser refusing to complete the request at all — the
  // server is down, or CORS blocked it before any response was readable.
  if (error.status === 0) {
    return NETWORK_FAILURE;
  }

  const body = error.error as Record<string, unknown> | string | null;

  if (!body || typeof body === 'string') {
    return {
      status: error.status,
      title: error.statusText || 'Request failed',
      detail: typeof body === 'string' && body ? body : `The API returned ${error.status}.`,
    };
  }

  const fieldErrors = body['errors'] as Record<string, string[]> | undefined;

  // AuthController answers a bad login with a bare { message } rather than a
  // problem document, so that shape is read here too. Without this a wrong
  // password shows the generic 401 text ("You need to sign in to do that"),
  // which is unhelpful on the sign-in form itself.
  const message = body['message'] as string | undefined;

  return {
    status: error.status,
    title: (body['title'] as string) ?? titleFor(error),
    detail: (body['detail'] as string) ?? message ?? defaultDetail(error.status, fieldErrors),
    traceId: body['traceId'] as string | undefined,
    fieldErrors,
  };
}

function titleFor(error: HttpErrorResponse): string {
  if (error.statusText && error.statusText !== 'OK') {
    return error.statusText;
  }

  return error.status === 401 ? 'Sign-in failed' : 'Request failed';
}

function defaultDetail(status: number, fieldErrors?: Record<string, string[]>): string {
  if (fieldErrors) {
    const messages = Object.values(fieldErrors).flat();

    if (messages.length) {
      return messages.join(' ');
    }
  }

  switch (status) {
    case 401:
      return 'You need to sign in to do that.';
    case 403:
      return 'Your account is not allowed to do that.';
    case 404:
      return 'That record does not exist.';
    case 409:
      return 'That action conflicts with the current state of the record.';
    default:
      return `The API returned ${status}.`;
  }
}
