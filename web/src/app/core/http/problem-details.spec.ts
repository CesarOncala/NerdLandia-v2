import { HttpErrorResponse } from '@angular/common/http';
import { FormControl, FormGroup } from '@angular/forms';
import {
  applyProblemToForm,
  errorStatus,
  problemMessage,
  toProblemDetails,
  unwrapError,
  validationMessages,
} from './problem-details';

const httpError = (status: number, error: unknown = null) =>
  new HttpErrorResponse({ status, error, statusText: 'x' });

describe('problem details', () => {
  it('reads the ProblemDetails body', () => {
    const problem = toProblemDetails(httpError(409, { title: 'Conflito', detail: 'Já existe.' }));
    expect(problem).toEqual({ title: 'Conflito', detail: 'Já existe.', status: 409 });
  });

  it('handles string bodies, empty bodies and non-HTTP errors', () => {
    expect(toProblemDetails(httpError(500, 'boom')).title).toBe('boom');
    expect(toProblemDetails(httpError(502)).status).toBe(502);
    expect(toProblemDetails(new Error('x'))).toEqual({ status: 0 });
  });

  it('unwraps errors wrapped by resources', () => {
    const inner = httpError(404);
    const wrapped = new Error('wrapped', { cause: inner });
    expect(unwrapError(wrapped)).toBe(inner);
    expect(errorStatus(wrapped)).toBe(404);
    expect(errorStatus('nope')).toBe(0);
  });

  it('prefers validation messages, then detail, then status messages', () => {
    expect(
      problemMessage(
        httpError(400, { errors: { name: ['Nome obrigatório.'], q: ['Curta demais.'] } }),
      ),
    ).toBe('Nome obrigatório. Curta demais.');
    expect(problemMessage(httpError(409, { detail: 'Já existe.' }))).toBe('Já existe.');
    expect(problemMessage(httpError(0))).toContain('conexão');
    expect(problemMessage(httpError(503))).toContain('fora do ar');
    expect(problemMessage(httpError(500))).toContain('Algo deu errado');
    expect(problemMessage(httpError(418, { title: 'Sou um bule' }))).toBe('Sou um bule');
    expect(problemMessage(httpError(418), 'Padrão')).toBe('Padrão');
  });

  it('flattens validation messages', () => {
    expect(validationMessages({ errors: { a: ['1', '2'], b: [] } })).toEqual(['1']);
    expect(validationMessages({})).toEqual([]);
  });

  it('maps field errors onto the form case-insensitively', () => {
    const form = new FormGroup({ email: new FormControl(''), name: new FormControl('') });
    const unmatched = applyProblemToForm(
      form,
      httpError(400, { errors: { Email: ['E-mail inválido.'], other: ['Outro erro.'] } }),
    );
    expect(form.controls.email.getError('server')).toBe('E-mail inválido.');
    expect(form.controls.email.touched).toBe(true);
    expect(form.controls.name.errors).toBeNull();
    expect(unmatched).toEqual(['Outro erro.']);
  });
});
