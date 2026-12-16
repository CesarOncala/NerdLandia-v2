import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatMenuModule } from '@angular/material/menu';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { filter, switchMap } from 'rxjs';
import { ListsService } from '../../core/api/lists.service';
import type { ListKind, UserListSummary } from '../../core/models/api.models';
import { NotificationService } from '../../core/notify/notification.service';
import { EmptyState } from '../../shared/components/empty-state/empty-state';
import { ErrorState } from '../../shared/components/error-state/error-state';
import { Skeleton } from '../../shared/components/skeleton/skeleton';
import { SteamBadge } from '../../shared/components/steam-badge/steam-badge';
import { openConfirm } from '../../shared/dialogs/confirm-dialog';
import { ListFormDialog, ListFormDialogData } from '../../shared/dialogs/list-form-dialog';
import { ListCover } from './list-cover';

@Component({
  selector: 'nl-lists-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    SteamBadge,
    RouterLink,
    DatePipe,
    MatButtonModule,
    MatMenuModule,
    MatTooltipModule,
    ListCover,
    Skeleton,
    EmptyState,
    ErrorState,
  ],
  templateUrl: './lists-page.html',
  styleUrl: './lists-page.scss',
})
export class ListsPage {
  private readonly listsApi = inject(ListsService);
  private readonly dialog = inject(MatDialog);
  private readonly notifications = inject(NotificationService);

  protected readonly lists = rxResource({ stream: () => this.listsApi.getAll(), defaultValue: [] });
  protected readonly placeholders = [0, 1, 2, 3];

  protected listIcon(kind: ListKind): string {
    if (kind === 'favorites') return 'favorite';
    return kind === 'steam' ? 'sports_esports' : 'collections_bookmark';
  }

  protected create(): void {
    this.openForm({}).subscribe((saved) => {
      if (!saved) return;
      this.notifications.success(`Lista "${saved.name}" criada.`);
      this.lists.reload();
    });
  }

  protected edit(list: UserListSummary): void {
    this.openForm({ list }).subscribe((saved) => {
      if (!saved) return;
      this.notifications.success('Lista atualizada.');
      this.lists.reload();
    });
  }

  protected remove(list: UserListSummary): void {
    if (list.kind === 'favorites') return;
    openConfirm(this.dialog, {
      title: 'Excluir lista?',
      message: `"${list.name}" e os ${list.itemCount} itens dela serão excluídos. Essa ação não pode ser desfeita.`,
      confirmLabel: 'Excluir',
      danger: true,
    })
      .pipe(
        filter((confirmed) => confirmed === true),
        switchMap(() => this.listsApi.delete(list.id)),
      )
      .subscribe(() => {
        this.notifications.success(`Lista "${list.name}" excluída.`);
        this.lists.reload();
      });
  }

  private openForm(data: ListFormDialogData) {
    return this.dialog
      .open<ListFormDialog, ListFormDialogData, UserListSummary>(ListFormDialog, {
        data,
        width: '480px',
        maxWidth: '94vw',
      })
      .afterClosed();
  }
}
