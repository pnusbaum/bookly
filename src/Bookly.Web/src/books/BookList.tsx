import { statusLabels, type Book } from './types'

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
    <table className="book-list">
      <thead>
        <tr>
          <th>Tytuł</th>
          <th>Autorzy</th>
          <th>Status</th>
          <th>Lokalizacja</th>
          <th>Wypożyczona</th>
          <th>Ocena</th>
          <th />
        </tr>
      </thead>
      <tbody>
        {books.map((book) => (
          <tr key={book.id}>
            <td>
              <strong>{book.title}</strong>
              {book.subtitle && <div className="muted">{book.subtitle}</div>}
            </td>
            <td>{book.authors}</td>
            <td>{statusLabels[book.status]}</td>
            <td>{book.location}</td>
            <td>
              {book.borrower}
              {book.borrowedAt && <div className="muted">{book.borrowedAt.slice(0, 10)}</div>}
            </td>
            <td>{book.rating ? '★'.repeat(book.rating) : ''}</td>
            <td className="actions">
              <button type="button" onClick={() => onEdit(book)}>Edytuj</button>
              <button type="button" className="danger" onClick={() => onDelete(book)}>Usuń</button>
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}
