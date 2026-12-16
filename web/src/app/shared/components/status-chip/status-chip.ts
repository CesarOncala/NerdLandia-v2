import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import type { ListItemStatus, MediaType } from '../../../core/models/api.models';
import { statusIcon, statusLabel } from '../../../core/util/labels';

@Component({
  selector: 'nl-status-chip',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span class="material-symbols-rounded" aria-hidden="true">{{ icon() }}</span>
    {{ label() }}
  `,
  host: {
    '[style.--chip-color]': 'color()',
    '[attr.data-status]': 'status()',
  },
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      padding: 3px 10px 3px 6px;
      border-radius: 999px;
      font-size: 0.78rem;
      font-weight: 600;
      line-height: 1.4;
      color: var(--chip-color);
      background: color-mix(in srgb, var(--chip-color) 16%, transparent);
      border: 1px solid color-mix(in srgb, var(--chip-color) 35%, transparent);
      white-space: nowrap;
    }
    span {
      font-size: 16px;
      font-variation-settings: 'FILL' 1;
    }
  `,
})
export class StatusChip {
  readonly status = input.required<ListItemStatus>();
  readonly type = input<MediaType | null>(null);

  protected readonly label = computed(() => statusLabel(this.status(), this.type()));
  protected readonly icon = computed(() => statusIcon(this.status()));
  protected readonly color = computed(() => `var(--nl-status-${this.status()})`);
}
