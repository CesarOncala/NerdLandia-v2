import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { HttpErrorResponse } from '@angular/common/http';
import { EmptyState } from './empty-state/empty-state';
import { ErrorState } from './error-state/error-state';
import { RatingStars } from './rating-stars/rating-stars';
import { Skeleton } from './skeleton/skeleton';
import { StarRatingInput } from './star-rating-input/star-rating-input';
import { StatusChip } from './status-chip/status-chip';
import { BrandLogo } from './brand-logo/brand-logo';

describe('small shared components', () => {
  it('RatingStars describes the value', async () => {
    const { rerender, container } = await render(RatingStars, { inputs: { value: 3.5 } });
    expect(screen.getByRole('img', { name: 'Nota 3,5 de 5 estrelas' })).toBeTruthy();
    expect(container.querySelectorAll('.star.full').length).toBe(3);
    expect(container.querySelectorAll('.star.half').length).toBe(1);
    await rerender({ inputs: { value: 4 } });
    expect(screen.getByRole('img', { name: 'Nota 4 de 5 estrelas' })).toBeTruthy();
    await rerender({ inputs: { value: null } });
    expect(screen.getByRole('img', { name: 'Sem nota' })).toBeTruthy();
  });

  it('StarRatingInput emits picks, toggles off the current value and clears', async () => {
    const user = userEvent.setup();
    const emitted: (number | null)[] = [];
    const { fixture, rerender } = await render(StarRatingInput, { inputs: { value: null } });
    fixture.componentInstance.valueChange.subscribe((value) => emitted.push(value));
    await user.click(screen.getByRole('button', { name: '4 estrelas' }));
    expect(emitted).toEqual([4]);
    await rerender({ inputs: { value: 4 }, partialUpdate: true });
    expect(screen.getByRole('button', { name: '4 estrelas' }).getAttribute('aria-pressed')).toBe(
      'true',
    );
    await user.click(screen.getByRole('button', { name: '4 estrelas' }));
    await user.click(screen.getByRole('button', { name: 'Limpar' }));
    expect(emitted).toEqual([4, null, null]);
  });

  it('StarRatingInput can be disabled', async () => {
    await render(StarRatingInput, { inputs: { value: 3, disabled: true } });
    expect((screen.getByRole('button', { name: '3 estrelas' }) as HTMLButtonElement).disabled).toBe(
      true,
    );
    expect(screen.queryByRole('button', { name: 'Limpar' })).toBeNull();
  });

  it('StatusChip shows a type-aware label', async () => {
    const { container } = await render(StatusChip, {
      inputs: { status: 'inProgress', type: 'game' },
    });
    expect(screen.getByText(/Jogando/)).toBeTruthy();
    expect((container as HTMLElement).getAttribute('data-status')).toBe('inProgress');
  });

  it('EmptyState renders title, message and projected actions', async () => {
    await render(
      `<nl-empty-state icon="inbox" title="Nada aqui" message="Tente depois"><button>Ação</button></nl-empty-state>`,
      {
        imports: [EmptyState],
      },
    );
    expect(screen.getByRole('heading', { name: 'Nada aqui' })).toBeTruthy();
    expect(screen.getByText('Tente depois')).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Ação' })).toBeTruthy();
  });

  it('ErrorState maps the error and emits retry', async () => {
    const user = userEvent.setup();
    const retry = vi.fn();
    await render(ErrorState, {
      inputs: { error: new HttpErrorResponse({ status: 503 }) },
      on: { retry },
    });
    expect(screen.getByText(/fora do ar/)).toBeTruthy();
    await user.click(screen.getByRole('button', { name: 'Tentar novamente' }));
    expect(retry).toHaveBeenCalled();
  });

  it('Skeleton exposes its variant and is hidden from assistive tech', async () => {
    const { container } = await render(Skeleton, { inputs: { variant: 'poster' } });
    const host = container as HTMLElement;
    expect(host.getAttribute('data-variant')).toBe('poster');
    expect(host.getAttribute('aria-hidden')).toBe('true');
  });

  it('BrandLogo can hide the name', async () => {
    const { rerender } = await render(BrandLogo);
    expect(screen.getByText('Lândia')).toBeTruthy();
    await rerender({ inputs: { showName: false } });
    expect(screen.queryByText('Lândia')).toBeNull();
  });
});
