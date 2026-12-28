import { useState } from 'react'

interface Props {
  url: string | null
  title: string
}

export function BookCover({ url, title }: Props) {
  // Pamiętamy adres, który się nie wczytał: po zmianie okładki próbujemy od nowa
  const [failedUrl, setFailedUrl] = useState<string | null>(null)

  if (!url || url === failedUrl) {
    return <div className="cover cover-empty" aria-hidden="true">{title.charAt(0).toUpperCase()}</div>
  }

  return (
    <img
      className="cover"
      src={thumbnailUrl(url)}
      alt=""
      loading="lazy"
      referrerPolicy="no-referrer"
      onError={() => setFailedUrl(url)}
    />
  )
}

// Open Library podaje dużą okładkę (-L); do miniatury wystarczy średnia (-M)
function thumbnailUrl(url: string) {
  return url.startsWith('https://covers.openlibrary.org/') ? url.replace(/-L\.jpg$/, '-M.jpg') : url
}
