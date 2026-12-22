import { useEffect, useEffectEvent, useRef, useState, type ChangeEvent } from 'react'
import { BarcodeDetector, prepareZXingModule } from 'barcode-detector/ponyfill'
import wasmUrl from 'zxing-wasm/reader/zxing_reader.wasm?url'

// Moduł WebAssembly serwujemy z naszej strony, a nie z zewnętrznego CDN
prepareZXingModule({
  overrides: {
    locateFile: (path, prefix) => (path.endsWith('.wasm') ? wasmUrl : prefix + path),
  },
})

const detector = new BarcodeDetector({ formats: ['ean_13'] })

interface Props {
  onDetected: (isbn: string) => void
  onClose: () => void
}

export default function IsbnScanner({ onDetected, onClose }: Props) {
  const videoRef = useRef<HTMLVideoElement>(null)
  const [error, setError] = useState<string | null>(null)
  const [otherCode, setOtherCode] = useState<string | null>(null)
  const photoRef = useRef<HTMLInputElement>(null)
  const [photoStatus, setPhotoStatus] = useState<string | null>(null)

  function accept(isbn: string) {
    navigator.vibrate?.(100)
    onDetected(isbn)
  }

  // Zawsze najnowsza wersja funkcji od rodzica, bez restartu kamery przy każdym renderze
  const detected = useEffectEvent(accept)

  async function handlePhoto(event: ChangeEvent<HTMLInputElement>) {
    const input = event.target
    const photo = input.files?.[0]
    if (!photo) return
    setPhotoStatus('Odczytuję zdjęcie…')
    try {
      const values = await readPhoto(photo)
      const isbn = findIsbn(values)
      if (isbn) {
        accept(isbn)
        return
      }
      setPhotoStatus(
        values.length > 0
          ? `Na zdjęciu jest kod ${values[0]}, ale to nie jest ISBN książki.`
          : 'Nie widzę kodu na zdjęciu. Zrób je bliżej i sprawdź, czy kod jest ostry.',
      )
    } catch {
      setPhotoStatus('Nie udało się odczytać zdjęcia.')
    } finally {
      // Bez tego wybranie tego samego pliku drugi raz nie wywoła onChange
      input.value = ''
    }
  }

  useEffect(() => {
    let stream: MediaStream | null = null
    let timer = 0
    let stopped = false

    async function start() {
      try {
        if (!navigator.mediaDevices) {
          throw new Error('insecure')
        }
        stream = await navigator.mediaDevices.getUserMedia({
          video: {
            facingMode: 'environment',
            // Domyślne 640x480 to za mało, żeby odczytać kod z większej odległości
            width: { ideal: 1920 },
            height: { ideal: 1080 },
          },
          audio: false,
        })
        const video = videoRef.current
        if (stopped || !video) {
          // Skaner zamknięto, zanim aparat się uruchomił
          stream.getTracks().forEach((track) => track.stop())
          return
        }
        video.srcObject = stream
        await video.play()
        await improveFocus(stream.getVideoTracks()[0])
        if (stopped) return
        void scan()

      } catch (err) {
        if (!stopped) setError(cameraErrorMessage(err))
      }
    }

    async function scan() {
      const video = videoRef.current
      if (stopped || !video) return
      try {
        const values = (await detector.detect(video)).map((code) => code.rawValue)
        const isbn = findIsbn(values)
        if (isbn) {
          detected(isbn)
          return
        }
        if (values.length > 0) setOtherCode(values[0])
      } catch {
        // Pierwsze klatki bywają puste, po prostu próbujemy dalej
      }
      timer = window.setTimeout(scan, 200)
    }

    void start()

    // Sprzątanie: bez tego aparat (i jego lampka) zostaje włączony po zamknięciu skanera
    return () => {
      stopped = true
      window.clearTimeout(timer)
      stream?.getTracks().forEach((track) => track.stop())
    }
  }, [])

  return (
    <div className="scanner">
      {error ? (
        <p className="error">{error}</p>
      ) : (
        <>
          <p className="scanner-status" role="status">
            {otherCode
              ? `Widzę kod ${otherCode}, ale to nie jest ISBN książki.`
              : 'Skieruj aparat na kod kreskowy z tyłu książki, z odległości 20–30 cm.'}
          </p>
          <video ref={videoRef} muted playsInline />
        </>
      )}

      {photoStatus && <p className="scanner-status" role="status">{photoStatus}</p>}
      <input
        ref={photoRef}
        type="file"
        accept="image/*"
        capture="environment"
        hidden
        onChange={handlePhoto}
      />
      <div className="scanner-actions">
        <button type="button" onClick={() => photoRef.current?.click()}>Zrób zdjęcie kodu</button>
        <button type="button" onClick={onClose}>Zamknij aparat</button>
      </div>
    </div>
  )
}

// Kod EAN-13 z prefiksem 978/979 to ISBN; inne kody (np. produktów) tylko pokazujemy
function findIsbn(values: string[]) {
  return values.find((value) => /^97[89]\d{10}$/.test(value))
}

// Zdjęcie z telefonu ma nawet 50 Mpx; po zmniejszeniu kod nadal jest czytelny, a pamięci starcza
async function readPhoto(photo: File) {
  const image = await createImageBitmap(photo, { resizeWidth: 2000, resizeQuality: 'high' })
  try {
    return (await detector.detect(image)).map((code) => code.rawValue)
  } finally {
    image.close() // jak Dispose() w C#: od razu zwalnia pamięć
  }
}

// focusMode i zoom działają w Chromium na Androidzie, ale brakuje ich w typach TypeScriptu
interface CameraCapabilities extends MediaTrackCapabilities {
  focusMode?: string[]
  zoom?: { min: number; max: number }
}

// Ciągły autofokus i zoom 2x: telefon można trzymać dalej, tam gdzie obiektyw łapie ostrość
async function improveFocus(track: MediaStreamTrack) {
  try {
    const capabilities: CameraCapabilities = track.getCapabilities()
    const settings: { focusMode?: string; zoom?: number } = {}
    if (capabilities.focusMode?.includes('continuous')) settings.focusMode = 'continuous'
    if (capabilities.zoom) {
      settings.zoom = Math.max(capabilities.zoom.min, Math.min(2, capabilities.zoom.max))
    }
    await track.applyConstraints({ advanced: [settings as MediaTrackConstraintSet] })
  } catch {
    // To tylko ulepszenie: bez niego skaner działa na ustawieniach domyślnych
  }
}

function cameraErrorMessage(err: unknown): string {
  if (err instanceof Error && err.message === 'insecure') {
    return 'Aparat działa tylko na stronie https:// (albo localhost).'
  }
  if (err instanceof DOMException && err.name === 'NotAllowedError') {
    return 'Brak zgody na użycie aparatu. Zezwól na nią w ustawieniach przeglądarki.'
  }
  if (err instanceof DOMException && err.name === 'NotFoundError') {
    return 'Nie znaleziono aparatu w tym urządzeniu.'
  }
  return 'Nie udało się uruchomić aparatu.'
}
