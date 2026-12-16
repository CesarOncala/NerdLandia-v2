import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import type { Trailer } from '../../core/models/api.models';
import { ImgFallbackDirective } from '../../shared/directives/img-fallback.directive';

const YOUTUBE_KEY = /^[\w-]{6,20}$/;

/** Builds the privacy-friendly embed URL, or null for an unexpected key. */
export function youtubeEmbedUrl(key: string): string | null {
  return YOUTUBE_KEY.test(key)
    ? `https://www.youtube-nocookie.com/embed/${key}?autoplay=1&rel=0&modestbranding=1`
    : null;
}

/**
 * "Lite" YouTube embed: only the thumbnail is loaded until the user clicks play, so no
 * third-party player (or cookies) are loaded up front.
 */
@Component({
  selector: 'nl-trailer-player',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ImgFallbackDirective],
  template: `
    <div class="frame">
      @if (playing() && embedUrl(); as url) {
        <iframe
          [src]="url"
          [title]="'Trailer: ' + trailer().name"
          allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture; fullscreen"
          allowfullscreen
          referrerpolicy="strict-origin-when-cross-origin"
        ></iframe>
      } @else {
        <button
          type="button"
          class="poster"
          (click)="play()"
          [attr.aria-label]="'Assistir: ' + trailer().name"
        >
          <img [nlImg]="trailer().thumbnailUrl" nlImgKind="still" alt="" width="480" height="360" />
          <span class="play" aria-hidden="true">
            <span class="material-symbols-rounded filled">play_arrow</span>
          </span>
        </button>
      }
    </div>
    <p class="name">{{ trailer().name }}</p>
  `,
  styles: `
    :host {
      display: block;
    }
    .frame {
      position: relative;
      aspect-ratio: 16 / 9;
      border-radius: var(--nl-radius);
      overflow: hidden;
      background: #000;
      box-shadow: 0 8px 24px rgb(0 0 0 / 40%);
    }
    iframe,
    .poster {
      position: absolute;
      inset: 0;
      width: 100%;
      height: 100%;
      border: 0;
    }
    .poster {
      padding: 0;
      cursor: pointer;
      background: #000;
      img {
        width: 100%;
        height: 100%;
        object-fit: cover;
        opacity: 0.85;
        transition:
          opacity 0.2s,
          transform 0.4s var(--nl-ease);
      }
      &:hover img,
      &:focus-visible img {
        opacity: 1;
        transform: scale(1.03);
      }
      &:focus-visible {
        outline-offset: -4px;
      }
    }
    .play {
      position: absolute;
      inset: 0;
      margin: auto;
      width: 68px;
      height: 68px;
      display: grid;
      place-items: center;
      border-radius: 50%;
      background: rgb(128 0 128 / 85%);
      box-shadow: 0 0 0 8px rgb(128 0 128 / 25%);
      color: #fff;
      transition: transform 0.2s var(--nl-ease);
      span {
        font-size: 40px;
      }
    }
    .poster:hover .play {
      transform: scale(1.08);
    }
    .name {
      margin-top: 8px;
      font-weight: 600;
      font-size: 0.92rem;
    }
  `,
})
export class TrailerPlayer {
  readonly trailer = input.required<Trailer>();

  private readonly sanitizer = inject(DomSanitizer);
  protected readonly playing = signal(false);

  protected readonly embedUrl = computed<SafeResourceUrl | null>(() => {
    const url = youtubeEmbedUrl(this.trailer().youtubeKey);
    // Safe: the host is fixed and the key is validated against a strict pattern.
    return url ? this.sanitizer.bypassSecurityTrustResourceUrl(url) : null;
  });

  protected play(): void {
    if (this.embedUrl()) this.playing.set(true);
    else window.open(this.trailer().url, '_blank', 'noopener');
  }
}
