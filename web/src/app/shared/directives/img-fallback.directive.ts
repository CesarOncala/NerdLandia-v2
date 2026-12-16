import { Directive, computed, input, signal } from '@angular/core';
import { IMAGE_PLACEHOLDERS, type ImageKind, resolveImage } from '../../core/util/image';

/**
 * `<img [nlImg]="url" nlImgKind="poster">` sets `src` to the URL, or to a local placeholder
 * when the URL is null/invalid or the image fails to load. Lazy-loads by default.
 */
@Directive({
  selector: 'img[nlImg]',
  host: {
    '[src]': 'src()',
    '[class.nl-img-fallback]': 'failed() || isPlaceholder()',
    '[attr.loading]': 'loading()',
    '[attr.decoding]': '"async"',
    '(error)': 'onError()',
  },
})
export class ImgFallbackDirective {
  readonly nlImg = input<string | null | undefined>();
  readonly nlImgKind = input<ImageKind>('poster');
  readonly loading = input<'lazy' | 'eager'>('lazy');

  /** URL that failed last; resets automatically when the input changes. */
  private readonly failedUrl = signal<string | null>(null);

  private readonly resolved = computed(() => resolveImage(this.nlImg(), this.nlImgKind()));
  protected readonly failed = computed(() => this.failedUrl() === this.resolved());
  protected readonly isPlaceholder = computed(
    () => this.resolved() === IMAGE_PLACEHOLDERS[this.nlImgKind()],
  );
  protected readonly src = computed(() =>
    this.failed() ? IMAGE_PLACEHOLDERS[this.nlImgKind()] : this.resolved(),
  );

  protected onError(): void {
    // Never loop if the placeholder itself fails.
    if (!this.failed()) this.failedUrl.set(this.resolved());
  }
}
