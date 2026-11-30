import { useTranslation } from 'react-i18next'
import { currentLanguage, localized } from '../../../i18n'
import { useApiClient } from '../../../shared/api/useApiClient'
import { useApiResource } from '../../../shared/api/useApiResource'
import { getVehicleDescription, type VehicleDescription } from '../description'

const notes = localized({
  fr: { unavailable: 'Traduction automatique indisponible : texte affiché dans sa langue d’origine.' },
  en: { unavailable: 'Automatic translation unavailable: the text is shown in its original language.' },
  es: { unavailable: 'Traducción automática no disponible: el texto se muestra en su idioma original.' },
})

interface VehicleDescriptionTextProps {
  vehicleId: string
  original: string | null
}

function VehicleDescriptionText({ vehicleId, original }: VehicleDescriptionTextProps) {
  useTranslation()
  const client = useApiClient()
  const language = currentLanguage()
  const resource = useApiResource<VehicleDescription | null>(
    (signal) => (original ? getVehicleDescription(client, vehicleId, language, signal) : Promise.resolve(null)),
    [client, vehicleId, language, original],
  )

  if (!original) {
    return <p>—</p>
  }

  const data = resource.status === 'ready' ? resource.data : null
  const translated = data?.status === 'Translated' && typeof data.text === 'string'

  return (
    <>
      <p lang={translated ? language : undefined}>{translated ? data.text : original}</p>
      {data?.status === 'Unavailable' ? <p className="field-hint">{notes.unavailable}</p> : null}
    </>
  )
}

export default VehicleDescriptionText