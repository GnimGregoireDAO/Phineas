import { currentLanguage } from '../../../i18n'
import { useId, useState } from 'react'
import { FeatureUnavailableDialog } from '../../../shared/ui/FeatureUnavailableDialog'
import { languageLabels, listingMessages } from '../messages'
import type { ListingLanguage } from '../types'
import { useListingDraft } from '../useListingDraft'
import AnnouncementList from './AnnouncementList'
import { listingLimits, validateListingText } from '../validation'
import '../listings.css'

const languages = Object.keys(languageLabels) as ListingLanguage[]

interface ListingDraftEditorProps {
  vehicleId: string
}

function ListingDraftEditor({ vehicleId }: ListingDraftEditorProps) {
  const [refreshVersion, setRefreshVersion] = useState(0)
  const [unavailableDialogOpen, setUnavailableDialogOpen] = useState(false)

  const draft = useListingDraft(vehicleId, () => {
  setRefreshVersion((current) => current + 1)
   })
  const [language, setLanguage] = useState<ListingLanguage>(() => currentLanguage())
  const [tone, setTone] = useState('')
  const headingId = useId()
  const languageId = useId()
  const toneId = useId()
  const titleId = useId()
  const descriptionId = useId()
  const reviewedId = useId()
  const errors = validateListingText(draft.title, draft.description)
  const generating = draft.phase === 'generating'
  const saving = draft.phase === 'saving'
  const aiEnabled = import.meta.env.VITE_AI_FEATURES_ENABLED !== 'false'

  return (
    <section aria-labelledby={headingId} className="panel listing-editor">
      <h2 id={headingId}>{listingMessages.title}</h2>
      <p className="field-hint">{listingMessages.intro}</p>

      <div className="listing-options">
        <div className="form-field">
          <label htmlFor={languageId}>{listingMessages.languageLabel}</label>
          <select
            id={languageId}
            onChange={(event) => setLanguage(event.target.value as ListingLanguage)}
            value={language}
          >
            {languages.map((value) => (
              <option key={value} value={value}>
                {languageLabels[value]}
              </option>
            ))}
          </select>
        </div>
        <div className="form-field">
          <label htmlFor={toneId}>{listingMessages.toneLabel}</label>
          <input
            id={toneId}
            maxLength={listingLimits.toneMaxLength}
            onChange={(event) => setTone(event.target.value)}
            placeholder={listingMessages.tonePlaceholder}
            type="text"
            value={tone}
          />
        </div>
        <button
          disabled={generating || saving}
          onClick={() => {
            if (!aiEnabled) {
              setUnavailableDialogOpen(true)
              return
            }
            void draft.generate({ language, tone })
          }}
          type="button"
        >
          {generating
            ? listingMessages.generating
            : draft.hasGenerated
              ? listingMessages.regenerate
              : listingMessages.generate}
        </button>
      </div>

      {draft.generationError ? (
        <div className="form-banner" role="alert">
          <p>{draft.generationError}</p>
          <button disabled={generating} onClick={draft.retry} type="button">
            {listingMessages.retry}
          </button>
        </div>
      ) : null}

      {draft.suggestion ? (
        <div className="listing-suggestion" role="status">
          <p>{listingMessages.suggestionReady}</p>
          <p>
            <strong>{draft.suggestion.title}</strong>
          </p>
          <button onClick={draft.replaceWithSuggestion} type="button">
            {listingMessages.replace}
          </button>
        </div>
      ) : null}

      <div className="form-field">
        <label htmlFor={titleId}>{listingMessages.titleLabel}</label>
        <input
          aria-describedby={`${titleId}-counter`}
          aria-invalid={errors.title ? true : undefined}
          id={titleId}
          onChange={(event) => draft.setTitle(event.target.value)}
          type="text"
          value={draft.title}
        />
        <span className="listing-counter" id={`${titleId}-counter`}>
          {listingMessages.counter(draft.title.length, listingLimits.titleMaxLength)}
        </span>
        {errors.title ? <p className="field-error">{errors.title}</p> : null}
      </div>

      <div className="form-field">
        <label htmlFor={descriptionId}>{listingMessages.descriptionLabel}</label>
        <textarea
          aria-describedby={`${descriptionId}-counter`}
          aria-invalid={errors.description ? true : undefined}
          id={descriptionId}
          onChange={(event) => draft.setDescription(event.target.value)}
          rows={8}
          value={draft.description}
        />
        <span className="listing-counter" id={`${descriptionId}-counter`}>
          {listingMessages.counter(draft.description.length, listingLimits.descriptionMaxLength)}
        </span>
        {errors.description ? <p className="field-error">{errors.description}</p> : null}
      </div>

      <label className="listing-review" htmlFor={reviewedId}>
        <input
          checked={draft.reviewed}
          id={reviewedId}
          onChange={(event) => draft.setReviewed(event.target.checked)}
          type="checkbox"
        />
        {listingMessages.reviewedLabel}
      </label>

      <div className="form-actions">
        <button disabled={!draft.canSave || saving || generating} onClick={draft.save} type="button">
          {saving ? listingMessages.saving : listingMessages.save}
        </button>
      </div>

      {draft.saveError ? (
        <p className="form-banner" role="alert">
          {draft.saveError}
        </p>
      ) : null}

      {draft.saved ? (
        <p className="listing-saved" role="status">
          {listingMessages.saved}
        </p>
      ) : null}

      {unavailableDialogOpen ? (
        <FeatureUnavailableDialog
          feature="listing"
          onClose={() => setUnavailableDialogOpen(false)}
        />
      ) : null}

   <AnnouncementList
  key={vehicleId}
  vehicleId={vehicleId}
  refreshVersion={refreshVersion}
/>
    </section>
  )
}

export default ListingDraftEditor