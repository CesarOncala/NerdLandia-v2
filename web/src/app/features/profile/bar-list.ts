import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export interface BarDatum {
  label: string;
  value: number;
  icon?: string;
}

/**
 * Minimal horizontal bar chart in plain HTML/CSS: one hue, every bar labelled with its
 * name and value, so it reads like a table (and is one for screen readers).
 */
@Component({
  selector: 'nl-bar-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <table>
      <caption class="nl-sr-only">
        {{
          caption()
        }}
      </caption>
      <tbody>
        @for (row of rows(); track row.label) {
          <tr [title]="row.label + ': ' + row.value">
            <th scope="row">
              @if (row.icon) {
                <span class="material-symbols-rounded" aria-hidden="true">{{ row.icon }}</span>
              }
              {{ row.label }}
            </th>
            <td>
              <span class="track" aria-hidden="true">
                <span class="bar" [style.width.%]="row.percent"></span>
              </span>
              <span class="value">{{ row.value }}</span>
            </td>
          </tr>
        }
      </tbody>
    </table>
  `,
  styles: `
    table {
      width: 100%;
      border-collapse: separate;
      border-spacing: 0 10px;
    }
    th {
      width: 40%;
      padding-right: 12px;
      text-align: left;
      font-weight: 500;
      color: var(--nl-muted);
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
      max-width: 160px;
      span {
        font-size: 18px;
        vertical-align: -4px;
        margin-right: 6px;
      }
    }
    td {
      display: flex;
      align-items: center;
      gap: 10px;
    }
    .track {
      flex: 1;
      height: 10px;
      border-radius: 999px;
      background: rgb(255 255 255 / 6%);
      overflow: hidden;
    }
    .bar {
      display: block;
      height: 100%;
      min-width: 4px;
      border-radius: 4px;
      background: linear-gradient(90deg, var(--nl-brand-strong), var(--nl-brand-bright));
      transition: width 0.6s var(--nl-ease);
    }
    tr:hover .bar {
      filter: brightness(1.15);
    }
    .value {
      min-width: 2ch;
      text-align: right;
      font-weight: 700;
      font-variant-numeric: tabular-nums;
    }
  `,
})
export class BarList {
  readonly data = input<BarDatum[]>([]);
  readonly caption = input('');

  protected readonly rows = computed(() => {
    const max = Math.max(1, ...this.data().map((datum) => datum.value));
    return this.data().map((datum) => ({ ...datum, percent: (datum.value / max) * 100 }));
  });
}
