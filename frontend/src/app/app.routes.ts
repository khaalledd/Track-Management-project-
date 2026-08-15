import { Routes } from '@angular/router';
import { ShellComponent } from './layout/shell.component';

/**
 * Every page lazily loads. With four routes this changes little today, but it
 * keeps the initial bundle to the shell and means adding a heavy screen later
 * costs nothing to the tracks page.
 */
export const routes: Routes = [
  {
    path: '',
    component: ShellComponent,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'tracks' },
      {
        path: 'tracks',
        title: 'Tracks · Music Distribution',
        loadComponent: () =>
          import('./features/tracks/track-list.component').then((m) => m.TrackListComponent),
      },
      {
        path: 'tracks/:id',
        title: 'Track · Music Distribution',
        loadComponent: () =>
          import('./features/tracks/track-detail.component').then((m) => m.TrackDetailComponent),
      },
      {
        path: 'artists',
        title: 'Artists · Music Distribution',
        loadComponent: () =>
          import('./features/artists/artist-list.component').then((m) => m.ArtistListComponent),
      },
      {
        path: 'dsps',
        title: 'DSPs · Music Distribution',
        loadComponent: () =>
          import('./features/dsps/dsp-list.component').then((m) => m.DspListComponent),
      },
      { path: '**', redirectTo: 'tracks' },
    ],
  },
];
