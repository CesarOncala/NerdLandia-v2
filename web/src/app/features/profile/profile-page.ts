import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { RouterLink } from '@angular/router';
import { AccountService } from '../../core/api/account.service';
import { AuthStore } from '../../core/auth/auth.store';
import { applyProblemToForm, problemMessage } from '../../core/http/problem-details';
import { NotificationService } from '../../core/notify/notification.service';
import { detailsLinkFromCatalogId, initials } from '../../core/util/format';
import {
  LIST_ITEM_STATUSES,
  MEDIA_TYPES,
  statusIcon,
  statusLabel,
  typeIcon,
  typeLabel,
} from '../../core/util/labels';
import { formatScore } from '../../core/util/rating';
import { EmptyState } from '../../shared/components/empty-state/empty-state';
import { ErrorState } from '../../shared/components/error-state/error-state';
import { RatingStars } from '../../shared/components/rating-stars/rating-stars';
import { Skeleton } from '../../shared/components/skeleton/skeleton';
import { StatusChip } from '../../shared/components/status-chip/status-chip';
import { ImgFallbackDirective } from '../../shared/directives/img-fallback.directive';
import { BarDatum, BarList } from './bar-list';
import { SteamImport } from './steam-import';

const URL_PATTERN = /^https?:\/\/\S+$/i;

@Component({
  selector: 'nl-profile-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    RouterLink,
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    ImgFallbackDirective,
    RatingStars,
    StatusChip,
    Skeleton,
    EmptyState,
    ErrorState,
    BarList,
    SteamImport,
  ],
  templateUrl: './profile-page.html',
  styleUrl: './profile-page.scss',
})
export class ProfilePage {
  protected readonly auth = inject(AuthStore);
  private readonly account = inject(AccountService);
  private readonly notifications = inject(NotificationService);

  protected readonly stats = rxResource({ stream: () => this.account.stats() });
  protected readonly editing = signal(false);
  protected readonly saving = signal(false);
  protected readonly formError = signal<string | null>(null);
  protected readonly detailsLink = detailsLinkFromCatalogId;
  protected readonly formatScore = formatScore;

  protected readonly form = inject(NonNullableFormBuilder).group({
    displayName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(60)]],
    avatarUrl: ['', [Validators.pattern(URL_PATTERN)]],
  });

  protected readonly userInitials = computed(() => initials(this.auth.user()?.displayName));

  protected readonly cards = computed(() => {
    if (!this.stats.hasValue()) return [];
    const stats = this.stats.value();
    return [
      { label: 'Títulos nas listas', value: String(stats.totalItems), icon: 'library_books' },
      { label: 'Concluídos', value: String(stats.byStatus.completed), icon: 'check_circle' },
      { label: 'Em andamento', value: String(stats.byStatus.inProgress), icon: 'play_circle' },
      { label: 'Quero ver/jogar', value: String(stats.byStatus.planned), icon: 'bookmark' },
    ];
  });

  protected readonly byType = computed<BarDatum[]>(() => {
    if (!this.stats.hasValue()) return [];
    const stats = this.stats.value();
    return MEDIA_TYPES.map((type) => ({
      label: typeLabel(type, true),
      value: stats.byType[type],
      icon: typeIcon(type),
    }));
  });

  protected readonly byStatus = computed<BarDatum[]>(() => {
    if (!this.stats.hasValue()) return [];
    const stats = this.stats.value();
    return LIST_ITEM_STATUSES.map((status) => ({
      label: statusLabel(status),
      value: stats.byStatus[status],
      icon: statusIcon(status),
    }));
  });

  protected readonly genres = computed<BarDatum[]>(() =>
    this.stats.hasValue()
      ? this.stats.value().topGenres.map((genre) => ({ label: genre.name, value: genre.count }))
      : [],
  );

  protected startEdit(): void {
    const user = this.auth.user();
    if (!user) return;
    this.form.reset({ displayName: user.displayName, avatarUrl: user.avatarUrl ?? '' });
    this.formError.set(null);
    this.editing.set(true);
  }

  protected save(): void {
    const displayName = this.form.controls.displayName.value.trim();
    this.form.controls.displayName.setValue(displayName);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.formError.set(null);
    this.account
      .updateMe({ displayName, avatarUrl: this.form.controls.avatarUrl.value.trim() || null })
      .subscribe({
        next: (user) => {
          this.auth.updateUser(user);
          this.saving.set(false);
          this.editing.set(false);
          this.notifications.success('Perfil atualizado.');
        },
        error: (error: unknown) => {
          this.saving.set(false);
          const unmatched = applyProblemToForm(this.form, error);
          if (unmatched.length || !this.form.invalid) this.formError.set(problemMessage(error));
        },
      });
  }
}
