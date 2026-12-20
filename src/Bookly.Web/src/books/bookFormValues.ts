import type { Book, BookInput, ReadingStatus, BookMetadata } from './types'

export interface BookFormValues {
  isbn13: string
  title: string
  subtitle: string
  authors: string
  publisher: string
  publishedYear: string
  pageCount: string
  language: string
  coverUrl: string
  status: ReadingStatus
  location: string
  borrower: string
  borrowedAt: string // yyyy-MM-dd z <input type="date">
  rating: string
  notes: string
}

export type FieldErrors = Partial<Record<keyof BookFormValues, string>>

export function toFormValues(book?: Book): BookFormValues {
  return {
    isbn13: book?.isbn13 ?? '',
    title: book?.title ?? '',
    subtitle: book?.subtitle ?? '',
    authors: book?.authors ?? '',
    publisher: book?.publisher ?? '',
    publishedYear: book?.publishedYear?.toString() ?? '',
    pageCount: book?.pageCount?.toString() ?? '',
    language: book?.language ?? '',
    coverUrl: book?.coverUrl ?? '',
    status: book?.status ?? 'ToRead',
    location: book?.location ?? '',
    borrower: book?.borrower ?? '',
    borrowedAt: book?.borrowedAt?.slice(0, 10) ?? '',
    rating: book?.rating?.toString() ?? '',
    notes: book?.notes ?? '',
  }
}

const text = (value: string) => (value.trim() === '' ? null : value.trim())
const int = (value: string) => (value.trim() === '' ? null : Number(value))

export function toBookInput(v: BookFormValues): BookInput {
  return {
    isbn13: text(v.isbn13.replace(/[-\s]/g, '')),
    title: v.title.trim(),
    subtitle: text(v.subtitle),
    authors: v.authors.trim(),
    publisher: text(v.publisher),
    publishedYear: int(v.publishedYear),
    pageCount: int(v.pageCount),
    language: text(v.language),
    coverUrl: text(v.coverUrl),
    status: v.status,
    location: text(v.location),
    borrower: text(v.borrower),
    borrowedAt: v.borrowedAt ? `${v.borrowedAt}T00:00:00Z` : null,
    rating: int(v.rating),
    notes: text(v.notes),
  }
}

// Zastępuje wszystkie dane katalogowe, żeby nic nie zostało po poprzednio pobranej książce.
// Pól własnych (status, ocena, lokalizacja, wypożyczenie, notatki) nie dotyka.
export function applyMetadata(values: BookFormValues, found: BookMetadata): BookFormValues {
  return {
    ...values,
    isbn13: found.isbn13,
    title: found.title ?? '',
    subtitle: found.subtitle ?? '',
    authors: found.authors ?? '',
    publisher: found.publisher ?? '',
    publishedYear: found.publishedYear?.toString() ?? '',
    pageCount: found.pageCount?.toString() ?? '',
    language: found.language ?? '',
    coverUrl: found.coverUrl ?? '',
  }
}
// API zwraca klucze błędów jako "Title" albo "title" – sprowadzamy do nazw pól formularza
export function toFieldErrors(errors: Record<string, string[]>): FieldErrors {
  const result: FieldErrors = {}
  for (const [key, messages] of Object.entries(errors)) {
    const field = (key.charAt(0).toLowerCase() + key.slice(1)) as keyof BookFormValues
    result[field] = messages.join(' ')
  }
  return result
}
