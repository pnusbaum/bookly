import { statusLabels, type Book } from './types'
import { BookCover } from './BookCover'

interface Props {
  books: Book[]
  onEdit: (book: Book) => void
  onDelete: (book: Book) => void
}

export function BookList({ books, onEdit, onDelete }: Props) {
  if (books.length === 0) {
    return <p className="muted">Brak książek.</p>
  }

  return (
        <ul className="book-list">
      {books.map((book) => (
        <li key={book.id} className="book-card">
          <BookCover url={book.coverUrl} title={book.title} />
          <div className="book-info">
            <strong>{book.title}</strong>
            {book.subtitle && <div className="muted">{book.subtitle}</div>}
            <div>{book.authors}</div>
            <div className="book-tags">
              <span className={`tag status-${book.status}`}>{statusLabels[book.status]}</span>
              {book.rating && (
                <span role="img" aria-label={`Ocena: ${book.rating} z 5`}>{'★'.repeat(book.rating)}</span>
              )}
              {book.location && <span className="muted">📍 {book.location}</span>}
            </div>
            {book.borrower && (
              <div className="borrowed">
                Wypożyczona: {book.borrower}
                {book.borrowedAt && ` (${book.borrowedAt.slice(0, 10)})`}
              </div>
            )}
            <div className="actions">
              <button type="button" onClick={() => onEdit(book)}>Edytuj</button>
              <button type="button" className="danger" onClick={() => onDelete(book)}>Usuń</button>
            </div>
          </div>
        </li>
      ))}
    </ul>
  )
}
