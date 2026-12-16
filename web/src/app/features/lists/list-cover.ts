import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { ImgFallbackDirective } from '../../shared/directives/img-fallback.directive';

/** Collage of up to four posters used as a list cover. */
@Component({
  selector: 'nl-list-cover',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ImgFallbackDirective],
  template: `
    @if (covers().length) {
      <div class="collage" [attr.data-count]="covers().length">
        @for (url of covers(); track $index) {
          <img [nlImg]="url" nlImgKind="poster" alt="" />
        }
      </div>
    } @else {
      <div class="empty">
        <span class="material-symbols-rounded" aria-hidden="true">{{ icon() }}</span>
      </div>
    }
  `,
  styles: `
    :host {
      display: block;
      aspect-ratio: 16 / 10;
      overflow: hidden;
      background: var(--nl-surface-2);
    }
    .collage {
      display: grid;
      height: 100%;
      gap: 2px;
      grid-template-columns: repeat(4, 1fr);
    }
    .collage[data-count='1'] {
      grid-template-columns: 1fr;
    }
    .collage[data-count='2'] {
      grid-template-columns: repeat(2, 1fr);
    }
    .collage[data-count='3'] {
      grid-template-columns: repeat(3, 1fr);
    }
    img {
      width: 100%;
      height: 100%;
      object-fit: cover;
    }
    .collage[data-count='1'] img {
      object-position: center 20%;
    }
    .empty {
      height: 100%;
      display: grid;
      place-items: center;
      background:
        radial-gradient(circle at 30% 20%, rgb(128 0 128 / 45%), transparent 60%),
        var(--nl-surface-2);
      span {
        font-size: 56px;
        color: var(--nl-brand-bright);
        opacity: 0.7;
      }
    }
  `,
})
export class ListCover {
  readonly urls = input<string[]>([]);
  readonly icon = input('collections_bookmark');

  protected readonly covers = computed(() => this.urls().slice(0, 4));
}
