import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { problemMessage } from '../../../core/http/problem-details';
import { EmptyState } from '../empty-state/empty-state';

@Component({
  selector: 'nl-error-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [EmptyState, MatButtonModule],
  template: `
    <nl-empty-state icon="cloud_off" [title]="title()" [message]="message()">
      <button mat-flat-button type="button" (click)="retry.emit()">Tentar novamente</button>
    </nl-empty-state>
  `,
})
export class ErrorState {
  readonly error = input<unknown>(null);
  readonly title = input('Não foi possível carregar');
  readonly retry = output();

  protected readonly message = computed(() => problemMessage(this.error()));
}
