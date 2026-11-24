import { Scanner, type IDetectedBarcode, type IScannerError } from '@yudiel/react-qr-scanner'

interface QrScannerProps {
  onScan: (code: string) => void
  onError: (error: IScannerError) => void
}

// Thin wrapper over the camera scanner. Only the vehicle stock token is decoded;
// the token is meaningless outside Phineas and carries no personal data.
export default function QrScanner({ onScan, onError }: QrScannerProps) {
  const handleScan = (detectedCodes: IDetectedBarcode[]) => {
    const first = detectedCodes[0]

    if (first?.rawValue) {
      onScan(first.rawValue)
    }
  }

  return (
    <Scanner
      allowMultiple={false}
      constraints={{ facingMode: 'environment' }}
      formats={['qr_code']}
      onError={onError}
      onScan={handleScan}
      styles={{ video: { width: '100%' } }}
    />
  )
}
