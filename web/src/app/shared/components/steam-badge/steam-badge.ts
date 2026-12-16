import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Pill that marks lists imported from Steam. */
@Component({
  selector: 'nl-steam-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'nl-steam-badge', title: 'Importada da Steam' },
  template: `
    <span class="material-symbols-rounded" aria-hidden="true">sports_esports</span>
    <span>Steam</span>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      padding: 2px 8px 2px 6px;
      border-radius: 999px;
      background: rgb(102 192 244 / 16%);
      border: 1px solid rgb(102 192 244 / 40%);
      color: var(--nl-steam-positive);
      font-size: 0.75rem;
      font-weight: 700;
      letter-spacing: 0.02em;
      line-height: 1.4;
      vertical-align: middle;
      white-space: nowrap;
    }
    .material-symbols-rounded {
      font-size: 16px;
    }
  `,
})
export class SteamBadge {}
