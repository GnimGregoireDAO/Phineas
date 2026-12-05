import { useState } from 'react'
import { useApiClient } from '../../shared/api/useApiClient'
import { generateListing, saveAnnouncementDraft } from './api'
import { describeGenerationError, describeSaveError } from './errors'
import type { Announcement, ListingDraft, ListingLanguage } from './types'
import { canSaveListing } from './validation'

export interface GenerationOptions {
  language: ListingLanguage
  tone: string
}

export type ListingPhase = 'idle' | 'generating' | 'saving'

export function useListingDraft(vehicleId: string,
  onSaved?: () => void,) {
  const client = useApiClient()
  const [title, setTitleValue] = useState('')
  const [description, setDescriptionValue] = useState('')
  const [reviewed, setReviewed] = useState(false)
  const [suggestion, setSuggestion] = useState<ListingDraft | null>(null)
  const [phase, setPhase] = useState<ListingPhase>('idle')
  const [generationError, setGenerationError] = useState<string>()
  const [saveError, setSaveError] = useState<string>()
  const [saved, setSaved] = useState<Announcement | null>(null)
  const [lastOptions, setLastOptions] = useState<GenerationOptions | null>(null)

  function apply(draft: ListingDraft) {
    setTitleValue(draft.title)
    setDescriptionValue(draft.description)
    setReviewed(false)
    setSuggestion(null)
  }

  async function generate(options: GenerationOptions) {
    setLastOptions(options)
    setPhase('generating')
    setGenerationError(undefined)
    setSaved(null)

    try {
      const draft = await generateListing(client, {
        vehicleId,
        language: options.language,
        tone: options.tone,
      })

      if (!title.trim() && !description.trim()) {
        apply(draft)
      } else {
        setSuggestion(draft)
      }
    } catch (error) {
      setGenerationError(describeGenerationError(error))
    } finally {
      setPhase('idle')
    }
  }

  function retry() {
    if (lastOptions) {
      void generate(lastOptions)
    }
  }

  function replaceWithSuggestion() {
    if (suggestion) {
      apply(suggestion)
    }
  }

  function setTitle(value: string) {
    setTitleValue(value)
    setReviewed(false)
    setSaved(null)
  }

  function setDescription(value: string) {
    setDescriptionValue(value)
    setReviewed(false)
    setSaved(null)
  }

  async function save() {
    if (!reviewed || !canSaveListing(title, description)) {
      return
    }

    setPhase('saving')
    setSaveError(undefined)

    try {
      const announcement = await saveAnnouncementDraft(client, {
        vehicleId,
        title: title.trim(),
        description: description.trim(),
      })
      setSaved(announcement)
      setReviewed(false)
      onSaved?.()
    } catch (error) {
      setSaveError(describeSaveError(error))
    } finally {
      setPhase('idle')
    }
  }

  return {
    title,
    description,
    reviewed,
    suggestion,
    phase,
    generationError,
    saveError,
    saved,
    hasGenerated: lastOptions !== null,
    canSave: reviewed && canSaveListing(title, description),
    setTitle,
    setDescription,
    setReviewed,
    generate,
    retry,
    replaceWithSuggestion,
    save,
  }
}