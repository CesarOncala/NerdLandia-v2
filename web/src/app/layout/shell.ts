import { BreakpointObserver } from '@angular/cdk/layout';
import { A11yModule } from '@angular/cdk/a11y';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDividerModule } from '@angular/material/divider';
import { MatMenuModule } from '@angular/material/menu';
import { MatTooltipModule } from '@angular/material/tooltip';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthSessionService } from '../core/auth/auth-session.service';
import { AuthStore } from '../core/auth/auth.store';
import { initials } from '../core/util/format';
import { BrandLogo } from '../shared/components/brand-logo/brand-logo';
import { ImgFallbackDirective } from '../shared/directives/img-fallback.directive';
import { SearchBox } from './search-box';

interface NavLink {
  label: string;
  icon: string;
  link: string;
  queryParams?: Record<string, string>;
  exact?: boolean;
  private?: boolean;
}

@Component({
  selector: 'nl-shell',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    A11yModule,
    MatButtonModule,
    MatMenuModule,
    MatDividerModule,
    MatTooltipModule,
    BrandLogo,
    SearchBox,
    ImgFallbackDirective,
  ],
  templateUrl: './shell.html',
  styleUrl: './shell.scss',
})
export class Shell {
  protected readonly auth = inject(AuthStore);
  private readonly session = inject(AuthSessionService);
  private readonly router = inject(Router);

  protected readonly isMock = environment.useMock;
  protected readonly year = new Date().getFullYear();
  protected readonly isDesktop = toSignal(
    inject(BreakpointObserver)
      .observe('(min-width: 1024px)')
      .pipe(map((state) => state.matches)),
    { initialValue: true },
  );
  protected readonly drawerOpen = signal(false);
  protected readonly sidebarInert = computed(() => !this.isDesktop() && !this.drawerOpen());
  protected readonly userInitials = computed(() => initials(this.auth.user()?.displayName));

  protected readonly browseLinks: NavLink[] = [
    { label: 'Início', icon: 'home', link: '/', exact: true },
    { label: 'Explorar', icon: 'explore', link: '/buscar', exact: true },
    { label: 'Filmes', icon: 'movie', link: '/buscar', queryParams: { tipo: 'movie' } },
    { label: 'Séries e animes', icon: 'live_tv', link: '/buscar', queryParams: { tipo: 'tv' } },
    { label: 'Jogos', icon: 'sports_esports', link: '/buscar', queryParams: { tipo: 'game' } },
  ];

  protected readonly libraryLinks: NavLink[] = [
    { label: 'Minhas listas', icon: 'collections_bookmark', link: '/listas' },
    { label: 'Meu perfil', icon: 'monitoring', link: '/perfil' },
  ];

  constructor() {
    this.router.events
      .pipe(filter((event) => event instanceof NavigationEnd))
      .subscribe(() => this.drawerOpen.set(false));

    effect(() => {
      if (this.isDesktop()) this.drawerOpen.set(false);
    });
  }

  protected toggleDrawer(): void {
    this.drawerOpen.update((open) => !open);
  }

  protected closeDrawer(): void {
    this.drawerOpen.set(false);
  }

  protected logout(): void {
    this.session.logout();
  }
}
