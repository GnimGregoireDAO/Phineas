import { localized } from '../../i18n'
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

const messages = localized({
    fr: {
        nameRequired: 'Le nom est obligatoire.',
        nameTooLong: `Le nom ne peut pas dépasser ${clientLimits.maxNameLength} caractères.`,
        emailRequired: 'Le courriel est obligatoire.',
        emailInvalid: 'Le courriel n’est pas valide.',
        emailTooLong: `Le courriel ne peut pas dépasser ${clientLimits.maxEmailLength} caractères.`,
        phoneInvalid: 'Le téléphone ne peut contenir que des chiffres, des espaces et + - ( ) .',
        phoneTooLong: `Le téléphone ne peut pas dépasser ${clientLimits.maxPhoneLength} caractères.`,
        addressTooLong: `L’adresse ne peut pas dépasser ${clientLimits.maxAddressLength} caractères.`,
    },
    en: {
        nameRequired: 'The name is required.',
        nameTooLong: `The name cannot exceed ${clientLimits.maxNameLength} characters.`,
        emailRequired: 'The email is required.',
        emailInvalid: 'The email is not valid.',
        emailTooLong: `The email cannot exceed ${clientLimits.maxEmailLength} characters.`,
        phoneInvalid: 'The phone can only contain digits, spaces and + - ( ) .',
        phoneTooLong: `The phone cannot exceed ${clientLimits.maxPhoneLength} characters.`,
        addressTooLong: `The address cannot exceed ${clientLimits.maxAddressLength} characters.`,
    },
    es: {
        nameRequired: 'El nombre es obligatorio.',
        nameTooLong: `El nombre no puede superar los ${clientLimits.maxNameLength} caracteres.`,
        emailRequired: 'El correo es obligatorio.',
        emailInvalid: 'El correo no es válido.',
        emailTooLong: `El correo no puede superar los ${clientLimits.maxEmailLength} caracteres.`,
        phoneInvalid: 'El teléfono solo puede contener dígitos, espacios y + - ( ) .',
        phoneTooLong: `El teléfono no puede superar los ${clientLimits.maxPhoneLength} caracteres.`,
        addressTooLong: `La dirección no puede superar los ${clientLimits.maxAddressLength} caracteres.`,
    },
})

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