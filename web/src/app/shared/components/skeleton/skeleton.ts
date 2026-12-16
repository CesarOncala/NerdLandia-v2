import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Shimmering placeholder block. Size it with CSS (width/height/aspect-ratio). */
@Component({
  selector: 'nl-skeleton',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '',
  host: {
    'aria-hidden': 'true',
    class: 'nl-skeleton',
    '[attr.data-variant]': 'variant()',
  },
  styles: `
    :host {
      display: block;
      border-radius: var(--nl-radius-sm);
      background: linear-gradient(
        100deg,
        var(--nl-surface-2) 30%,
        var(--nl-surface-3) 50%,
        var(--nl-surface-2) 70%
      );
      background-size: 300% 100%;
      animation: shimmer 1.4s ease-in-out infinite;
    }
    :host([data-variant='poster']) {
      aspect-ratio: 2 / 3;
      border-radius: var(--nl-radius);
    }
    :host([data-variant='backdrop']) {
      aspect-ratio: 16 / 9;
      border-radius: var(--nl-radius);
    }
    :host([data-variant='text']) {
      height: 0.9em;
      margin: 0.35em 0;
    }
    :host([data-variant='title']) {
      height: 1.6em;
      width: 60%;
    }
    :host([data-variant='circle']) {
      border-radius: 50%;
      aspect-ratio: 1;
    }
    @keyframes shimmer {
      from {
        background-position: 100% 0;
      }
      to {
        background-position: 0 0;
      }
    }
  `,
})
export class Skeleton {
  readonly variant = input<'poster' | 'backdrop' | 'text' | 'title' | 'circle' | 'block'>('block');
}
