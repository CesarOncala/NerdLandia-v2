import { registerLocaleData } from '@angular/common';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID, provideZonelessChangeDetection } from '@angular/core';
import { MATERIAL_ANIMATIONS } from '@angular/material/core';

registerLocaleData(localePt, 'pt-BR');

/** Providers shared by every unit test. */
export default [
  provideZonelessChangeDetection(),
  { provide: LOCALE_ID, useValue: 'pt-BR' },
  { provide: MATERIAL_ANIMATIONS, useValue: { animationsDisabled: true } },
];
