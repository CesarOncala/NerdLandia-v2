import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { withImageSize } from '../../core/util/image';
import { ImgFallbackDirective } from '../../shared/directives/img-fallback.directive';

export interface LightboxData {
  images: string[];
  index: number;
  title: string;
}

/** Full-screen image viewer. Prev/next are buttons; Esc closes (handled by the dialog). */
@Component({
  selector: 'nl-lightbox-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [MatDialogModule, MatButtonModule, ImgFallbackDirective],
  template: `
    <div class="lightbox" role="document">
      <header>
        <span class="counter" aria-live="polite">{{ index() + 1 }} / {{ data.images.length }}</span>
        <button
          mat-icon-button
          type="button"
          mat-dialog-close
          aria-label="Fechar galeria"
          cdkFocusInitial
        >
          <span class="material-symbols-rounded" aria-hidden="true">close</span>
        </button>
      </header>
      <figure>
        <img
          [nlImg]="large()"
          nlImgKind="backdrop"
          loading="eager"
          [alt]="'Imagem ' + (index() + 1) + ' de ' + data.title"
        />
      </figure>
      @if (data.images.length > 1) {
        <button
          mat-icon-button
          type="button"
          class="nav prev"
          aria-label="Imagem anterior"
          (click)="move(-1)"
        >
          <span class="material-symbols-rounded" aria-hidden="true">chevron_left</span>
        </button>
        <button
          mat-icon-button
          type="button"
          class="nav next"
          aria-label="Próxima imagem"
          (click)="move(1)"
        >
          <span class="material-symbols-rounded" aria-hidden="true">chevron_right</span>
        </button>
      }
    </div>
  `,
  styles: `
    .lightbox {
      position: relative;
      width: min(1400px, 96vw);
      height: min(860px, 90vh);
      display: flex;
      flex-direction: column;
    }
    header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      color: var(--nl-muted);
    }
    figure {
      flex: 1;
      margin: 0;
      display: grid;
      place-items: center;
      min-height: 0;
    }
    img {
      max-width: 100%;
      max-height: 100%;
      object-fit: contain;
      border-radius: var(--nl-radius-sm);
    }
    .nav {
      position: absolute;
      top: 50%;
      transform: translateY(-50%);
      background: rgb(14 10 19 / 70%);
    }
    .prev {
      left: 4px;
    }
    .next {
      right: 4px;
    }
  `,
})
export class LightboxDialog {
  protected readonly data = inject<LightboxData>(MAT_DIALOG_DATA);
  protected readonly index = signal(this.data.index);
  protected readonly large = computed(() =>
    withImageSize(this.data.images[this.index()] ?? '', 'large'),
  );

  protected move(step: number): void {
    const count = this.data.images.length;
    this.index.update((value) => (value + step + count) % count);
  }
}
