import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'nl-brand-logo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <img src="/img/logo-heart.svg" alt="" width="30" height="27" />
    @if (showName()) {
      <span class="name">Nerd<strong>Lândia</strong></span>
    }
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 10px;
    }
    img {
      image-rendering: pixelated;
      filter: drop-shadow(0 0 10px rgb(161 42 160 / 55%));
    }
    .name {
      font-size: 1.2rem;
      font-weight: 500;
      letter-spacing: -0.02em;
      color: var(--nl-text);
    }
    strong {
      font-weight: 800;
      color: var(--nl-brand-bright);
    }
  `,
})
export class BrandLogo {
  readonly showName = input(true);
}
