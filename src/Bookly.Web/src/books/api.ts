import type { Book, BookInput, BookMetadata, ProblemDetails } from './types'

export class ApiError extends Error {
  readonly status: number
  readonly problem?: ProblemDetails

  constructor(status: number, problem?: ProblemDetails) {
    super(problem?.title ?? `HTTP ${status}`)
    this.status = status
    this.problem = problem
  }
}

async function request<T>(url: string, init?: RequestInit): Promise<T> {
  const response = await fetch(url, {
    ...init,
    headers: init?.body ? { 'Content-Type': 'application/json' } : undefined,
  })

  if (!response.ok) {
    const isJson = response.headers.get('Content-Type')?.includes('json') ?? false
    throw new ApiError(response.status, isJson ? await response.json() : undefined)
  }

  return response.status === 204 ? (undefined as T) : response.json()
}

export const booksApi = {
  list: () => 
    request<Book[]>('/api/books'),
  create: (book: BookInput) =>
    request<Book>('/api/books', { method: 'POST', body: JSON.stringify(book) }),
  update: (id: number, book: BookInput) =>
    request<Book>(`/api/books/${id}`, { method: 'PUT', body: JSON.stringify(book) }),
  remove: (id: number) => 
    request<void>(`/api/books/${id}`, { method: 'DELETE' }),
  lookup: (isbn: string) =>
    request<BookMetadata>(`/api/books/lookup?isbn=${encodeURIComponent(isbn)}`),
}
