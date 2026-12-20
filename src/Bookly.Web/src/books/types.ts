export type ReadingStatus = 'ToRead' | 'Reading' | 'Read'

export const statusLabels: Record<ReadingStatus, string> = {
  ToRead: 'Do przeczytania',
  Reading: 'Czytam',
  Read: 'Przeczytana',
}

export interface Book {
  id: number
  isbn13: string | null
  title: string
  subtitle: string | null
  authors: string
  publisher: string | null
  publishedYear: number | null
  pageCount: number | null
  language: string | null
  coverUrl: string | null
  status: ReadingStatus
  location: string | null
  borrower: string | null
  borrowedAt: string | null
  rating: number | null
  notes: string | null
  createdAt: string
  updatedAt: string
}

export type BookInput = Omit<Book, 'id' | 'createdAt' | 'updatedAt'>

export interface ProblemDetails {
  title?: string
  detail?: string
  status?: number
  errors?: Record<string, string[]>
}

// Odpowiedź GET /api/books/lookup – każde pole poza ISBN może być puste
export interface BookMetadata {
  isbn13: string
  title: string | null
  subtitle: string | null
  authors: string | null
  publisher: string | null
  publishedYear: number | null
  pageCount: number | null
  language: string | null
  coverUrl: string | null
}
