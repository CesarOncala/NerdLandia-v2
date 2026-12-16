import { ChangeDetectionStrategy, Component } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'nl-not-found-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, MatButtonModule],
  template: `
    <div class="wrap">
      <img src="/img/logo-heart.svg" alt="" width="120" height="108" class="heart" />
      <p class="code" aria-hidden="true">404</p>
      <h1>Game over: página não encontrada</h1>
      <p>
        O endereço pode estar errado ou a página mudou de lugar. Que tal continuar de onde parou?
      </p>
      <div class="actions">
        <a mat-flat-button routerLink="/">Voltar ao início</a>
        <a mat-stroked-button routerLink="/buscar">Explorar o catálogo</a>
      </div>
    </div>
  `,
  styles: `
    .wrap {
      min-height: calc(100vh - var(--nl-topbar-height) - 160px);
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      text-align: center;
      gap: 12px;
      padding: 32px 16px;
    }
    .heart {
      image-rendering: pixelated;
      filter: grayscale(0.6) drop-shadow(0 0 24px rgb(161 42 160 / 50%));
      opacity: 0.85;
    }
    .code {
      font-size: clamp(4rem, 3rem + 6vw, 8rem);
      font-weight: 900;
      line-height: 1;
      letter-spacing: -0.04em;
      background: linear-gradient(135deg, var(--nl-brand-bright), var(--nl-accent));
      -webkit-background-clip: text;
      background-clip: text;
      color: transparent;
    }
    h1 {
      font-size: 1.5rem;
    }
    p {
      color: var(--nl-muted);
      max-width: 460px;
    }
    .actions {
      display: flex;
      gap: 10px;
      flex-wrap: wrap;
      justify-content: center;
      margin-top: 8px;
    }
  `,
})
export class NotFoundPage {}
