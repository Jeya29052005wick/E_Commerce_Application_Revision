import { HttpErrorResponse } from '@angular/common/http';
import { TimeoutError } from 'rxjs';

type ApiAction = 'save' | 'delete';
type AuthAction = 'login' | 'register';

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null;
}

function responseMessage(payload: unknown): string | null {
  if (typeof payload === 'string' && payload.trim()) {
    return payload;
  }
  if (!isRecord(payload)) {
    return null;
  }

  for (const key of ['message', 'detail', 'title']) {
    const value = payload[key];
    if (typeof value === 'string' && value.trim()) {
      return value;
    }
  }
  return null;
}

export function getApiErrorMessage(
  error: unknown,
  resource: string,
  action: ApiAction = 'save',
): string {
  if (!(error instanceof HttpErrorResponse)) {
    return `Something went wrong while saving the ${resource}. Please try again.`;
  }

  const serverMessage = responseMessage(error.error);
  if (serverMessage) {
    return serverMessage;
  }
  if (error.status === 0) {
    return `The ${resource} service is unavailable. Check your connection and try again.`;
  }
  if (error.status === 404) {
    return `The requested ${resource} could not be found.`;
  }
  if (action === 'delete' && (error.status === 400 || error.status === 409)) {
    return `This ${resource} could not be deleted because it may still be in use. Remove or reassign related records and try again.`;
  }
  if (error.status === 409) {
    return `The ${resource} conflicts with an existing record. Check for duplicate values and try again.`;
  }
  if (error.status === 400) {
    return `The ${resource} data was rejected. Check the form and try again.`;
  }
  return `Unable to ${action === 'delete' ? 'delete' : 'save'} the ${resource}. Please try again.`;
}

export function getCartApiErrorMessage(
  error: unknown,
  action: ApiAction = 'save',
): string {
  if (!(error instanceof HttpErrorResponse)) {
    return 'Something went wrong while updating your cart. Please try again.';
  }

  if (error.status === 0) {
    return 'The cart service is unavailable. Check your connection and try again.';
  }
  if (error.status === 401) {
    return 'Your session has expired. Please sign in again.';
  }
  if (error.status === 403) {
    return 'You do not have permission to make this cart change.';
  }
  if (error.status === 404) {
    return action === 'delete'
      ? 'This cart item could not be found. Refresh your cart and try again.'
      : 'The requested cart or product could not be found.';
  }
  if (error.status === 400) {
    return 'The cart change was rejected. Check the product availability and quantity.';
  }
  if (error.status >= 500) {
    return 'The cart service encountered an error. Please try again later.';
  }

  return getApiErrorMessage(error, 'cart', action);
}

export function getAuthErrorMessage(error: unknown, action: AuthAction): string {
  if (error instanceof TimeoutError) {
    return `The ${action} request timed out. Check that the API is responding. If registering, verify whether the account was created before trying again.`;
  }
  if (!(error instanceof HttpErrorResponse)) {
    return `Something went wrong while trying to ${action}. Please try again.`;
  }

  const serverMessage = responseMessage(error.error);
  if (serverMessage) {
    return serverMessage;
  }
  if (error.status === 0) {
    return 'The authentication service is unavailable. Check your connection and try again.';
  }
  if (action === 'login' && error.status === 401) {
    return 'The email address or password is incorrect.';
  }
  if (action === 'register' && (error.status === 400 || error.status === 409)) {
    return 'The account could not be created. Check your details or try a different email address.';
  }
  return `Unable to ${action}. Please try again.`;
}
