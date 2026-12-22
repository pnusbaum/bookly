import { useEffect, useEffectEvent, useRef, useState } from 'react'
import { BarcodeDetector, prepareZXingModule } from 'barcode-detector/ponyfill'
import wasmUrl from 'zxing-wasm/reader/zxing_reader.wasm?url'

// Moduł WebAssembly serwujemy z naszej strony, a nie z zewnętrznego CDN
prepareZXingModule({
  overrides: {
    locateFile: (path, prefix) => (path.endsWith('.wasm') ? wasmUrl : prefix + path),
  },
})

interface Props {
  onDetected: (isbn: string) => void
  onClose: () => void
}

export default function IsbnScanner({ onDetected, onClose }: Props) {
  const videoRef = useRef<HTMLVideoElement>(null)
  const [error, setError] = useState<string | null>(null)
  const [otherCode, setOtherCode] = useState<string | null>(null)
  // Zawsze najnowsza wersja funkcji od rodzica, bez restartu kamery przy każdym renderze
  const detected = useEffectEvent((isbn: string) => {
    navigator.vibrate?.(100)
    onDetected(isbn)
  })

  useEffect(() => {
    const detector = new BarcodeDetector({ formats: ['ean_13'] })
    let stream: MediaStream | null = null
    let timer = 0
    let stopped = false

    async function start() {
      try {
        if (!navigator.mediaDevices) {
          throw new Error('insecure')
        }
        stream = await navigator.mediaDevices.getUserMedia({
          video: { facingMode: 'environment' },
          audio: false,
        })
        const video = videoRef.current
        if (stopped || !video) return
        video.srcObject = stream
        await video.play()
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
        // Kod EAN-13 z prefiksem 978/979 to ISBN; inne kody (np. produktów) tylko pokazujemy
        const isbn = values.find((value) => /^97[89]\d{10}$/.test(value))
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
              : 'Skieruj aparat na kod kreskowy z tyłu książki.'}
          </p>
          <video ref={videoRef} muted playsInline />
        </>
      )}
      <button type="button" onClick={onClose}>Zamknij aparat</button>
    </div>
  )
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
