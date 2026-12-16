import { provideRouter } from '@angular/router';
import { render, screen, within } from '@testing-library/angular';
import { of } from 'rxjs';
import { listSummary } from '../../../testing/fixtures';
import { ListsService } from '../../core/api/lists.service';
import { NotificationService } from '../../core/notify/notification.service';
import { ListsPage } from './lists-page';

describe('ListsPage', () => {
  it('marks only the Steam list with the Steam badge', async () => {
    await render(ListsPage, {
      providers: [
        provideRouter([]),
        {
          provide: ListsService,
          useValue: {
            getAll: () =>
              of([
                listSummary(),
                listSummary({ id: 'l2', name: 'Biblioteca Steam', kind: 'steam', itemCount: 9 }),
                listSummary({ id: 'l3', name: 'Backlog', kind: 'custom' }),
              ]),
          },
        },
        { provide: NotificationService, useValue: { success: vi.fn() } },
      ],
    });
    const steamTitle = screen.getByRole('heading', { name: /Biblioteca Steam/ });
    expect(within(steamTitle).getByText('Steam')).toBeTruthy();
    expect(
      within(screen.getByRole('heading', { name: /Backlog/ })).queryByText('Steam'),
    ).toBeNull();
    expect(screen.getAllByText('Steam')).toHaveLength(1);
  });
});
