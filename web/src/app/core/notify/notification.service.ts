import { Injectable, inject } from '@angular/core';
import { MatSnackBar, MatSnackBarRef, TextOnlySnackBar } from '@angular/material/snack-bar';

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly snackBar = inject(MatSnackBar);

  success(message: string, action?: string): MatSnackBarRef<TextOnlySnackBar> {
    return this.snackBar.open(message, action ?? 'OK', {
      duration: 3500,
      panelClass: 'nl-snack-success',
    });
  }

  error(message: string): MatSnackBarRef<TextOnlySnackBar> {
    return this.snackBar.open(message, 'Fechar', {
      duration: 6000,
      panelClass: 'nl-snack-error',
      politeness: 'assertive',
    });
  }

  info(message: string): MatSnackBarRef<TextOnlySnackBar> {
    return this.snackBar.open(message, 'OK', { duration: 4000 });
  }
}
