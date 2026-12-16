import { HttpErrorResponse } from '@angular/common/http';
import type { AbstractControl, FormGroup } from '@angular/forms';
import type { ProblemDetails } from '../models/api.models';

/** Normalizes any HTTP error into a ProblemDetails object. */
export function toProblemDetails(input: unknown): ProblemDetails {
  const error = unwrapError(input);
  if (error instanceof HttpErrorResponse) {
    const body: unknown = error.error;
    if (
      body &&
      typeof body === 'object' &&
      !(body instanceof Blob) &&
      !(body instanceof ProgressEvent)
    ) {
      const problem = body as ProblemDetails;
      return { ...problem, status: problem.status ?? error.status };
    }
    if (typeof body === 'string' && body.trim()) {
      return { status: error.status, title: body };
    }
    return { status: error.status, title: error.statusText || undefined };
  }
  return { status: 0 };
}

/**
 * Resources wrap non-Error values (like HttpErrorResponse) in an Error with `cause`.
 * This returns the original HTTP error when there is one.
 */
export function unwrapError(error: unknown): unknown {
  if (error instanceof Error && 'cause' in error && error.cause instanceof HttpErrorResponse) {
    return error.cause;
  }
  return error;
}

/** HTTP status of an error (0 for network/unknown errors). */
export function errorStatus(error: unknown): number {
  const unwrapped = unwrapError(error);
  return unwrapped instanceof HttpErrorResponse ? unwrapped.status : 0;
}

const STATUS_MESSAGES: Record<number, string> = {
  0: 'Não foi possível falar com o servidor. Verifique sua conexão.',
  400: 'Alguns dados não são válidos. Revise e tente de novo.',
  401: 'Você precisa entrar para continuar.',
  403: 'Você não tem permissão para fazer isso.',
  404: 'Não encontramos o que você procurou.',
  409: 'Esta ação entra em conflito com dados existentes.',
  429: 'Muitas requisições. Aguarde um pouco e tente de novo.',
  503: 'Um serviço externo está fora do ar. Tente novamente em instantes.',
};

/** First validation message of each field, flattened. */
export function validationMessages(problem: ProblemDetails): string[] {
  if (!problem.errors) return [];
  return Object.values(problem.errors)
    .map((messages) => messages[0])
    .filter((message): message is string => !!message);
}

/** A friendly pt-BR message for an error, preferring what the API said. */
export function problemMessage(error: unknown, fallback?: string): string {
  const problem = toProblemDetails(error);
  const validation = validationMessages(problem);
  if (validation.length > 0) return validation.join(' ');
  if (problem.detail) return problem.detail;
  const status = problem.status ?? 0;
  if (STATUS_MESSAGES[status]) return STATUS_MESSAGES[status];
  if (status >= 500) return fallback ?? 'Algo deu errado do nosso lado. Tente novamente.';
  return fallback ?? problem.title ?? 'Algo deu errado. Tente novamente.';
}

/**
 * Copies field errors from a ProblemDetails response to the matching form controls
 * (keys are matched case-insensitively, e.g. "Email" -> "email").
 * Returns the messages that did not match any control.
 */
export function applyProblemToForm(form: FormGroup, error: unknown): string[] {
  const problem = toProblemDetails(error);
  const unmatched: string[] = [];
  for (const [field, messages] of Object.entries(problem.errors ?? {})) {
    const control = findControl(form, field);
    if (control && messages.length > 0) {
      control.setErrors({ ...(control.errors ?? {}), server: messages[0] });
      control.markAsTouched();
    } else {
      unmatched.push(...messages);
    }
  }
  return unmatched;
}

function findControl(form: FormGroup, field: string): AbstractControl | null {
  const key = Object.keys(form.controls).find((name) => name.toLowerCase() === field.toLowerCase());
  return key ? form.controls[key] : null;
}
