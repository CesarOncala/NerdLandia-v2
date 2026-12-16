import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'nl-empty-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span class="icon material-symbols-rounded" aria-hidden="true">{{ icon() }}</span>
    <h2>{{ title() }}</h2>
    @if (message()) {
      <p>{{ message() }}</p>
    }
    <div class="actions"><ng-content /></div>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      align-items: center;
      text-align: center;
      gap: 10px;
      padding: 48px 16px;
      color: var(--nl-muted);
    }
    .icon {
      font-size: 56px;
      color: var(--nl-brand-bright);
      opacity: 0.8;
      background: rgb(128 0 128 / 18%);
      border-radius: 50%;
      padding: 18px;
    }
    h2 {
      color: var(--nl-text);
      font-size: 1.25rem;
    }
    p {
      max-width: 420px;
    }
    .actions {
      display: flex;
      gap: 8px;
      flex-wrap: wrap;
      justify-content: center;
      margin-top: 8px;
    }
    .actions:empty {
      display: none;
    }
  `,
})
export class EmptyState {
  readonly icon = input('inbox');
  readonly title = input.required<string>();
  readonly message = input<string | null>(null);
}
