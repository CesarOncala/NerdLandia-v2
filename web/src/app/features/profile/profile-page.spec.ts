import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { of } from 'rxjs';
import { authResponse, listItem, user } from '../../../testing/fixtures';
import { AccountService } from '../../core/api/account.service';
import { AuthStore } from '../../core/auth/auth.store';
import type { UserStats } from '../../core/models/api.models';
import { NotificationService } from '../../core/notify/notification.service';
import { ProfilePage } from './profile-page';

const stats: UserStats = {
  totalItems: 3,
  byStatus: { planned: 1, inProgress: 1, completed: 1, onHold: 0, dropped: 0 },
  byType: { movie: 1, tv: 1, game: 1 },
  topGenres: [{ name: 'RPG', count: 2 }],
  averageRating: 4.5,
  recentlyUpdated: [
    listItem({ title: 'Arcane', status: 'completed', type: 'tv', catalogId: 'tv:94605' }),
  ],
};

describe('ProfilePage', () => {
  it('shows user info, stats and edits the profile', async () => {
    localStorage.clear();
    const updateMe = vi.fn(() => of({ ...user, displayName: 'Ana Atualizada' }));
    const { fixture } = await render(ProfilePage, {
      providers: [
        provideRouter([]),
        { provide: AccountService, useValue: { stats: vi.fn(() => of(stats)), updateMe } },
        { provide: NotificationService, useValue: { success: vi.fn() } },
      ],
      configureTestBed: () => TestBed.inject(AuthStore).signIn(authResponse()),
    });
    await fixture.whenStable();
    expect(screen.getByRole('heading', { level: 1, name: 'Ana Nerd' })).toBeTruthy();
    expect(screen.getByText('Títulos nas listas')).toBeTruthy();
    expect(screen.getByText('4,5')).toBeTruthy();
    expect(screen.getByRole('table', { name: 'Títulos por gênero' })).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Arcane' }).getAttribute('href')).toBe(
      '/titulo/tv/94605',
    );

    const actor = userEvent.setup();
    await actor.click(screen.getByRole('button', { name: /Editar perfil/ }));
    const name = screen.getByLabelText(/Nome de exibição/);
    await actor.clear(name);
    await actor.type(name, 'Ana Atualizada');
    await actor.type(screen.getByLabelText(/URL do avatar/), 'nao-e-url');
    await actor.click(screen.getByRole('button', { name: 'Salvar' }));
    expect(updateMe).not.toHaveBeenCalled();
    await actor.clear(screen.getByLabelText(/URL do avatar/));
    await actor.click(screen.getByRole('button', { name: 'Salvar' }));
    expect(updateMe).toHaveBeenCalledWith({ displayName: 'Ana Atualizada', avatarUrl: null });
    expect(fixture.debugElement.injector.get(AuthStore).user()?.displayName).toBe('Ana Atualizada');
  });
});
