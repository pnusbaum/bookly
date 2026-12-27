import { useEffect, useMemo, useState } from 'react'
import { booksApi, SESSION_EXPIRED } from './books/api'
import { BookForm } from './books/BookForm'
import { BookList } from './books/BookList'
import type { Book } from './books/types'

function App() {
  const [books, setBooks] = useState<Book[] | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [editing, setEditing] = useState<Book | 'new' | null>(null)
  const [query, setQuery] = useState('')
  const [sessionExpired, setSessionExpired] = useState(false)

  useEffect(() => {
    const onExpired = () => setSessionExpired(true)
    window.addEventListener(SESSION_EXPIRED, onExpired)
    return () => window.removeEventListener(SESSION_EXPIRED, onExpired)
  }, [])

  async function reload() {
    try {
      setBooks(await booksApi.list())
      setError(null)
    } catch {
      setError('Nie udało się pobrać listy książek.')
    }
  }

  useEffect(() => {
    let ignore = false
    booksApi
      .list()
      .then((data) => {
        if (!ignore) setBooks(data)
      })
      .catch(() => {
        if (!ignore) setError('Nie udało się pobrać listy książek.')
      })
    return () => {
      ignore = true
    }
  }, [])

  const locations = useMemo(() => {
    const unique = new Set(books?.map((b) => b.location).filter((l): l is string => !!l))
    return [...unique].sort((a, b) => a.localeCompare(b, 'pl'))
  }, [books])

  const visibleBooks = useMemo(() => {
    const q = query.trim().toLocaleLowerCase('pl')
    const all = books ?? []
    const filtered = q
      ? all.filter((b) => `${b.title} ${b.authors}`.toLocaleLowerCase('pl').includes(q))
      : all
    return [...filtered].sort((a, b) => a.title.localeCompare(b.title, 'pl'))
  }, [books, query])

  async function handleSaved() {
    setEditing(null)
    await reload()
  }

  async function handleDelete(book: Book) {
    if (!confirm(`Usunąć „${book.title}”?`)) return
    try {
      await booksApi.remove(book.id)
      await reload()
    } catch {
      setError('Nie udało się usunąć książki.')
    }
  }

  return (
    <main>
      {sessionExpired && (
        <p className="session-expired" role="alert">
          Sesja wygasła.{' '}
          <a
            href="/?gcp-iap-mode=DO_SESSION_REFRESH"
            target="_blank"
            rel="noopener"
            onClick={() => setSessionExpired(false)}
          >
            Zaloguj się w nowej karcie
          </a>
          , a potem wróć tutaj i spróbuj ponownie.
        </p>
      )}
      <header className="app-header">
        <h1>Bookly</h1>
        <button type="button" onClick={() => setEditing('new')} disabled={editing !== null}>
          Dodaj książkę
        </button>
      </header>

      {editing && (
        <BookForm
          key={editing === 'new' ? 'new' : editing.id}
          book={editing === 'new' ? undefined : editing}
          locations={locations}
          onSaved={handleSaved}
          onCancel={() => setEditing(null)}
        />
      )}

      {error && <p className="error">{error}</p>}

      <input
        type="search"
        className="search"
        placeholder="Szukaj po tytule lub autorze…"
        value={query}
        onChange={(e) => setQuery(e.target.value)}
      />

      {books === null ? (
        <p className="muted">Wczytywanie…</p>
      ) : (
        <BookList books={visibleBooks} onEdit={setEditing} onDelete={handleDelete} />
      )}
    </main>
  )
}

export default App
