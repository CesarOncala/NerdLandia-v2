import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/auth/auth.guard';
import { Shell } from './layout/shell';

export const routes: Routes = [
  {
    path: '',
    component: Shell,
    children: [
      {
        path: '',
        pathMatch: 'full',
        title: 'NerdLândia',
        loadComponent: () => import('./features/home/home-page').then((m) => m.HomePage),
      },
      {
        path: 'buscar',
        title: 'Explorar · NerdLândia',
        loadComponent: () => import('./features/search/search-page').then((m) => m.SearchPage),
      },
      {
        path: 'titulo/:type/:sourceId',
        title: 'Detalhes · NerdLândia',
        loadComponent: () => import('./features/details/details-page').then((m) => m.DetailsPage),
      },
      {
        path: 'listas',
        canActivate: [authGuard],
        children: [
          {
            path: '',
            title: 'Minhas listas · NerdLândia',
            loadComponent: () => import('./features/lists/lists-page').then((m) => m.ListsPage),
          },
          {
            path: ':listId',
            title: 'Lista · NerdLândia',
            loadComponent: () =>
              import('./features/lists/list-detail-page').then((m) => m.ListDetailPage),
          },
        ],
      },
      {
        path: 'perfil',
        canActivate: [authGuard],
        title: 'Meu perfil · NerdLândia',
        loadComponent: () => import('./features/profile/profile-page').then((m) => m.ProfilePage),
      },
      {
        path: 'entrar',
        canActivate: [guestGuard],
        title: 'Entrar · NerdLândia',
        loadComponent: () => import('./features/auth/login-page').then((m) => m.LoginPage),
      },
      {
        path: 'cadastrar',
        canActivate: [guestGuard],
        title: 'Criar conta · NerdLândia',
        loadComponent: () => import('./features/auth/register-page').then((m) => m.RegisterPage),
      },
      {
        path: '**',
        title: 'Página não encontrada · NerdLândia',
        loadComponent: () =>
          import('./features/not-found/not-found-page').then((m) => m.NotFoundPage),
      },
    ],
  },
];
