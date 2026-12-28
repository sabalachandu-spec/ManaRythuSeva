import { HttpErrorResponse } from '@angular/common/http';

export function apiErrorMessage(error: unknown, fallback: string): string {
  if (!(error instanceof HttpErrorResponse)) {
    return fallback;
  }

  const body = error.error as { detail?: unknown; title?: unknown; message?: unknown } | null;
  if (typeof body?.detail === 'string') {
    return body.detail;
  }
  if (typeof body?.title === 'string') {
    return body.title;
  }
  if (typeof body?.message === 'string') {
    return body.message;
  }

  return fallback;
}
