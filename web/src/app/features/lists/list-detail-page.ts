import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  linkedSignal,
  signal,
} from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Title } from '@angular/platform-browser';
import { Router, RouterLink } from '@angular/router';
import { filter, switchMap } from 'rxjs';
import { ListsService } from '../../core/api/lists.service';
import { errorStatus } from '../../core/http/problem-details';
import type {
  ListItem,
  ListItemStatus,
  MediaType,
  UpdateListItemRequest,
  UserListSummary,
} from '../../core/models/api.models';
import { NotificationService } from '../../core/notify/notification.service';
import { SteamBadge } from '../../shared/components/steam-badge/steam-badge';
import { detailsLinkFromCatalogId } from '../../core/util/format';
import {
  LIST_ITEM_STATUSES,
  progressLabel,
  statusLabel,
  typeIcon,
  typeLabel,
} from '../../core/util/labels';
import { EmptyState } from '../../shared/components/empty-state/empty-state';
import { ErrorState } from '../../shared/components/error-state/error-state';
import { Skeleton } from '../../shared/components/skeleton/skeleton';
import { StarRatingInput } from '../../shared/components/star-rating-input/star-rating-input';
import { StatusChip } from '../../shared/components/status-chip/status-chip';
import { openConfirm } from '../../shared/dialogs/confirm-dialog';
import { ListFormDialog, ListFormDialogData } from '../../shared/dialogs/list-form-dialog';
import { ImgFallbackDirective } from '../../shared/directives/img-fallback.directive';
import { ItemEditDialog, ItemEditDialogData } from './item-edit-dialog';

export type SortKey = 'added' | 'updated' | 'title' | 'year' | 'rating';

export const SORT_OPTIONS: { value: SortKey; label: string }[] = [
  { value: 'added', label: 'Adicionados recentemente' },
  { value: 'updated', label: 'Atualizados recentemente' },
  { value: 'title', label: 'Título (A–Z)' },
  { value: 'year', label: 'Lançamento (mais novos)' },
  { value: 'rating', label: 'Minha nota' },
];

/** Pure filter + sort used by the page (exported for unit tests). */
export function filterAndSort(
  items: ListItem[],
  status: ListItemStatus | 'all',
  type: MediaType | 'all',
  sort: SortKey,
): ListItem[] {
  const filtered = items.filter(
    (item) =>
      (status === 'all' || item.status === status) && (type === 'all' || item.type === type),
  );
  const collator = new Intl.Collator('pt-BR', { sensitivity: 'base' });
  const compare: Record<SortKey, (a: ListItem, b: ListItem) => number> = {
    added: (a, b) => b.addedAt.localeCompare(a.addedAt),
    updated: (a, b) => b.updatedAt.localeCompare(a.updatedAt),
    title: (a, b) => collator.compare(a.title, b.title),
    year: (a, b) => (b.releaseYear ?? 0) - (a.releaseYear ?? 0),
    rating: (a, b) => (b.rating ?? 0) - (a.rating ?? 0) || collator.compare(a.title, b.title),
  };
  return [...filtered].sort(compare[sort]);
}

@Component({
  selector: 'nl-list-detail-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    SteamBadge,
    RouterLink,
    DatePipe,
    MatButtonModule,
    MatButtonToggleModule,
    MatFormFieldModule,
    MatSelectModule,
    MatTooltipModule,
    ImgFallbackDirective,
    StatusChip,
    StarRatingInput,
    Skeleton,
    EmptyState,
    ErrorState,
  ],
  templateUrl: './list-detail-page.html',
  styleUrl: './list-detail-page.scss',
})
export class ListDetailPage {
  readonly listId = input.required<string>();

  private readonly listsApi = inject(ListsService);
  private readonly dialog = inject(MatDialog);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);
  private readonly title = inject(Title);

  protected readonly list = rxResource({
    params: () => this.listId(),
    stream: ({ params }) => this.listsApi.get(params),
  });

  /** Local, optimistic copy of the items; resets whenever the list is (re)loaded. */
  protected readonly items = linkedSignal<ListItem[]>(() =>
    this.list.hasValue() ? this.list.value().items : [],
  );

  protected readonly statusFilter = signal<ListItemStatus | 'all'>('all');
  protected readonly typeFilter = signal<MediaType | 'all'>('all');
  protected readonly sort = signal<SortKey>('added');
  protected readonly saving = signal<ReadonlySet<string>>(new Set());

  protected readonly statuses = LIST_ITEM_STATUSES;
  protected readonly statusFilters: (ListItemStatus | 'all')[] = ['all', ...LIST_ITEM_STATUSES];
  protected readonly sortOptions = SORT_OPTIONS;
  protected readonly typeLabel = typeLabel;
  protected readonly typeIcon = typeIcon;
  protected readonly progressLabel = progressLabel;
  protected readonly detailsLink = detailsLinkFromCatalogId;
  protected readonly placeholders = [0, 1, 2, 3];

  protected readonly notFound = computed(() => errorStatus(this.list.error()) === 404);
  protected readonly visible = computed(() =>
    filterAndSort(this.items(), this.statusFilter(), this.typeFilter(), this.sort()),
  );
  protected readonly statusCounts = computed(() => {
    const counts = new Map<ListItemStatus | 'all', number>([['all', this.items().length]]);
    for (const item of this.items()) counts.set(item.status, (counts.get(item.status) ?? 0) + 1);
    return counts;
  });
  protected readonly typesPresent = computed(() => new Set(this.items().map((item) => item.type)));
  protected readonly bannerUrl = computed(
    () => this.items().find((item) => item.backdropUrl)?.backdropUrl ?? null,
  );

  constructor() {
    effect(() => {
      if (this.list.hasValue()) this.title.setTitle(`${this.list.value().name} · NerdLândia`);
    });
  }

  protected statusLabel(status: ListItemStatus | 'all', type?: MediaType): string {
    return status === 'all' ? 'Todos' : statusLabel(status, type);
  }

  protected changeStatus(item: ListItem, status: ListItemStatus): void {
    this.patch(item, { status }, `Status: ${statusLabel(status, item.type)}.`);
  }

  protected changeRating(item: ListItem, rating: number | null): void {
    this.patch(item, { rating }, rating ? `Nota ${rating} salva.` : 'Nota removida.');
  }

  protected editItem(item: ListItem): void {
    this.dialog
      .open<ItemEditDialog, ItemEditDialogData, UpdateListItemRequest>(ItemEditDialog, {
        data: { item },
        width: '520px',
        maxWidth: '94vw',
      })
      .afterClosed()
      .subscribe((body) => {
        if (body) this.patch(item, body, 'Alterações salvas.');
      });
  }

  protected removeItem(item: ListItem): void {
    const listName = this.list.value()?.name ?? 'a lista';
    openConfirm(this.dialog, {
      title: 'Remover da lista?',
      message: `"${item.title}" será removido de ${listName}.`,
      confirmLabel: 'Remover',
      danger: true,
    })
      .pipe(
        filter((confirmed) => confirmed === true),
        switchMap(() => this.listsApi.removeItem(this.listId(), item.id)),
      )
      .subscribe(() => {
        this.items.update((items) => items.filter((entry) => entry.id !== item.id));
        this.notifications.success(`"${item.title}" removido.`);
      });
  }

  protected editList(): void {
    const current = this.list.value();
    if (!current) return;
    this.dialog
      .open<ListFormDialog, ListFormDialogData, UserListSummary>(ListFormDialog, {
        data: { list: current },
        width: '480px',
        maxWidth: '94vw',
      })
      .afterClosed()
      .subscribe((saved) => {
        if (!saved) return;
        this.notifications.success('Lista atualizada.');
        this.list.reload();
      });
  }

  protected deleteList(): void {
    const current = this.list.value();
    if (!current || current.kind === 'favorites') return;
    openConfirm(this.dialog, {
      title: 'Excluir lista?',
      message: `"${current.name}" e os ${current.itemCount} itens dela serão excluídos. Essa ação não pode ser desfeita.`,
      confirmLabel: 'Excluir',
      danger: true,
    })
      .pipe(
        filter((confirmed) => confirmed === true),
        switchMap(() => this.listsApi.delete(current.id)),
      )
      .subscribe(() => {
        this.notifications.success(`Lista "${current.name}" excluída.`);
        void this.router.navigate(['/listas']);
      });
  }

  protected isSaving(item: ListItem): boolean {
    return this.saving().has(item.id);
  }

  /** Optimistic update: apply locally, roll back if the API refuses. */
  private patch(item: ListItem, body: UpdateListItemRequest, message: string): void {
    const previous = this.items();
    this.items.update((items) =>
      items.map((entry) => (entry.id === item.id ? { ...entry, ...body } : entry)),
    );
    this.setSaving(item.id, true);
    this.listsApi.updateItem(this.listId(), item.id, body).subscribe({
      next: (updated) => {
        this.setSaving(item.id, false);
        this.items.update((items) =>
          items.map((entry) => (entry.id === updated.id ? updated : entry)),
        );
        this.notifications.success(message);
      },
      error: () => {
        this.setSaving(item.id, false);
        this.items.set(previous);
      },
    });
  }

  private setSaving(id: string, value: boolean): void {
    this.saving.update((current) => {
      const next = new Set(current);
      if (value) next.add(id);
      else next.delete(id);
      return next;
    });
  }
}
