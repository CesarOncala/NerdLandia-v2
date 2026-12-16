import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatDividerModule } from '@angular/material/divider';
import { MatMenuModule } from '@angular/material/menu';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Router, RouterLink } from '@angular/router';
import { Observable, of, switchMap } from 'rxjs';
import { CatalogService } from '../../../core/api/catalog.service';
import { ListsService } from '../../../core/api/lists.service';
import { AuthStore } from '../../../core/auth/auth.store';
import type {
  CatalogItem,
  ListItemStatus,
  Membership,
  UserListSummary,
} from '../../../core/models/api.models';
import { LIST_ITEM_STATUSES, statusIcon, statusLabel } from '../../../core/util/labels';
import { NotificationService } from '../../../core/notify/notification.service';
import { ListFormDialog } from '../../dialogs/list-form-dialog';

type AddToListTarget = Pick<CatalogItem, 'id' | 'type' | 'sourceId' | 'title'>;

/**
 * "Adicionar à lista" menu: shows the user's lists, marks those that already contain the
 * title (membership endpoint) and lets the user add, change status or remove.
 * Anonymous users get a link to the login page instead.
 */
@Component({
  selector: 'nl-add-to-list-button',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [MatButtonModule, MatMenuModule, MatDividerModule, MatTooltipModule, RouterLink],
  templateUrl: './add-to-list-button.html',
  styleUrl: './add-to-list-button.scss',
})
export class AddToListButton {
  readonly item = input.required<AddToListTarget>();
  readonly variant = input<'flat' | 'tonal' | 'icon'>('flat');
  readonly changed = output<Membership[]>();

  protected readonly auth = inject(AuthStore);
  protected readonly router = inject(Router);
  private readonly catalog = inject(CatalogService);
  private readonly listsApi = inject(ListsService);
  private readonly notifications = inject(NotificationService);
  private readonly dialog = inject(MatDialog);

  protected readonly statuses = LIST_ITEM_STATUSES;
  protected readonly busy = signal(false);
  private readonly menuOpen = signal(false);

  protected readonly memberships = rxResource({
    params: () => (this.auth.isAuthenticated() ? this.item() : undefined),
    stream: ({ params }) => this.catalog.membership(params.type, params.sourceId),
    defaultValue: [],
  });

  protected readonly lists = rxResource<UserListSummary[], true | undefined>({
    params: () => (this.menuOpen() && this.auth.isAuthenticated() ? true : undefined),
    stream: () => this.listsApi.getAll(),
    defaultValue: [],
  });

  protected readonly membershipByList = computed(() => {
    const map = new Map<string, Membership>();
    const value = this.memberships.hasValue() ? this.memberships.value() : [];
    for (const membership of value) map.set(membership.listId, membership);
    return map;
  });

  protected readonly inAnyList = computed(() => this.membershipByList().size > 0);
  protected readonly buttonLabel = computed(() => {
    const count = this.membershipByList().size;
    if (count === 0) return 'Adicionar à lista';
    return count === 1 ? 'Em 1 lista' : `Em ${count} listas`;
  });

  protected statusLabel(status: ListItemStatus): string {
    return statusLabel(status, this.item().type);
  }

  protected statusIcon(status: ListItemStatus): string {
    return statusIcon(status);
  }

  protected onMenuOpened(): void {
    if (this.menuOpen()) this.lists.reload();
    this.menuOpen.set(true);
    this.memberships.reload();
  }

  protected choose(list: UserListSummary, status: ListItemStatus): void {
    const membership = this.membershipByList().get(list.id);
    if (membership?.status === status) return;
    const request: Observable<unknown> = membership
      ? this.listsApi.updateItem(list.id, membership.itemId, { status })
      : this.listsApi.addItem(list.id, { catalogId: this.item().id, status });
    const message = membership
      ? `Status atualizado para "${this.statusLabel(status)}".`
      : `"${this.item().title}" adicionado a ${list.name}.`;
    this.run(request, message);
  }

  protected remove(list: UserListSummary): void {
    const membership = this.membershipByList().get(list.id);
    if (!membership) return;
    this.run(
      this.listsApi.removeItem(list.id, membership.itemId),
      `"${this.item().title}" removido de ${list.name}.`,
    );
  }

  protected createList(): void {
    this.dialog
      .open(ListFormDialog, { width: '480px', maxWidth: '94vw' })
      .afterClosed()
      .pipe(
        switchMap((created: UserListSummary | undefined) =>
          created
            ? this.listsApi
                .addItem(created.id, { catalogId: this.item().id })
                .pipe(switchMap(() => of(created)))
            : of(undefined),
        ),
      )
      .subscribe((created) => {
        if (!created) return;
        this.notifications.success(`Lista "${created.name}" criada com "${this.item().title}".`);
        this.refresh();
      });
  }

  private run(request: Observable<unknown>, successMessage: string): void {
    this.busy.set(true);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.notifications.success(successMessage);
        this.refresh();
      },
      error: () => {
        this.busy.set(false);
        this.refresh();
      },
    });
  }

  private refresh(): void {
    this.memberships.reload();
    this.lists.reload();
    // Emit after the reload settles so parents get the fresh memberships.
    this.catalog
      .membership(this.item().type, this.item().sourceId)
      .subscribe({ next: (value) => this.changed.emit(value), error: () => undefined });
  }
}
