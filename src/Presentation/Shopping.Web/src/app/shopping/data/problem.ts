import { HttpErrorResponse } from '@angular/common/http';

/** Turns an API failure (ProblemDetails from ShoppingExceptionHandler) into a sentence for the user. */
export function describeError(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) return 'You seem to be offline. Try again when you are connected.';

    const problem = error.error as { title?: string; detail?: string } | null;
    if (problem?.detail) return problem.detail;
    if (problem?.title) return problem.title;
    return `Something went wrong (${error.status}).`;
  }

  return error instanceof Error ? error.message : 'Something went wrong.';
}
