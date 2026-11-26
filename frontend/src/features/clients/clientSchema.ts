import type { ClientInput } from './types'

export const clientLimits = {
    maxNameLength: 200,
    maxEmailLength: 254,
    maxPhoneLength: 30,
    maxAddressLength: 500,
} as const

const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/
const phonePattern = /^[0-9+\-(). ]+$/

export interface ClientFormValues {
    name: string
    email: string
    phone: string
    address: string
}

export const emptyClientFormValues: ClientFormValues = {
    name: '',
    email: '',
    phone: '',
    address: '',
}

const messages = {
    nameRequired: 'Le nom est obligatoire.',
    nameTooLong: `Le nom ne peut pas dépasser ${clientLimits.maxNameLength} caractères.`,
    emailRequired: 'Le courriel est obligatoire.',
    emailInvalid: 'Le courriel n’est pas valide.',
    emailTooLong: `Le courriel ne peut pas dépasser ${clientLimits.maxEmailLength} caractères.`,
    phoneInvalid: 'Le téléphone ne peut contenir que des chiffres, des espaces et + - ( ) .',
    phoneTooLong: `Le téléphone ne peut pas dépasser ${clientLimits.maxPhoneLength} caractères.`,
    addressTooLong: `L’adresse ne peut pas dépasser ${clientLimits.maxAddressLength} caractères.`,
}

export function validateClientInput(values: ClientFormValues): Record<string, string> {
    const errors: Record<string, string> = {}
    const name = values.name.trim()
    const email = values.email.trim()
    const phone = values.phone.trim()
    const address = values.address.trim()

    if (!name) {
        errors.name = messages.nameRequired
    } else if (name.length > clientLimits.maxNameLength) {
        errors.name = messages.nameTooLong
    }

    if (!email) {
        errors.email = messages.emailRequired
    } else if (email.length > clientLimits.maxEmailLength) {
        errors.email = messages.emailTooLong
    } else if (!emailPattern.test(email)) {
        errors.email = messages.emailInvalid
    }

    if (phone.length > clientLimits.maxPhoneLength) {
        errors.phone = messages.phoneTooLong
    } else if (phone && !phonePattern.test(phone)) {
        errors.phone = messages.phoneInvalid
    }

    if (address.length > clientLimits.maxAddressLength) {
        errors.address = messages.addressTooLong
    }

    return errors
}

export function toClientInput(values: ClientFormValues): ClientInput {
    return {
        name: values.name.trim(),
        email: values.email.trim().toLowerCase(),
        phone: values.phone.trim() || null,
        address: values.address.trim() || null,
    }
}