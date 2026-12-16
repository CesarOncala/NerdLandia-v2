import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { NotificationService } from './notification.service';

describe('NotificationService', () => {
  it('opens snackbars with the right options', () => {
    const open = vi.fn();
    TestBed.configureTestingModule({ providers: [{ provide: MatSnackBar, useValue: { open } }] });
    const service = TestBed.inject(NotificationService);
    service.success('Salvo');
    service.error('Falhou');
    service.info('Oi');
    expect(open).toHaveBeenNthCalledWith(
      1,
      'Salvo',
      'OK',
      expect.objectContaining({ duration: 3500 }),
    );
    expect(open).toHaveBeenNthCalledWith(
      2,
      'Falhou',
      'Fechar',
      expect.objectContaining({ politeness: 'assertive' }),
    );
    expect(open).toHaveBeenNthCalledWith(
      3,
      'Oi',
      'OK',
      expect.objectContaining({ duration: 4000 }),
    );
  });
});
