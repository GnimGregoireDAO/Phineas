import { SignIn } from '@clerk/react'
import type { ComponentProps } from 'react'

export const clerkAppearance: NonNullable<
  ComponentProps<typeof SignIn>['appearance']
> = {
  variables: {
    colorPrimary: '#c2410c',
    colorDanger: '#b91c1c',
    colorForeground: '#13233a',
    colorMutedForeground: '#4a5568',
    colorBackground: '#fffdf8',
    colorInput: '#fffdf8',
    colorInputForeground: '#13233a',
    colorNeutral: '#13233a',
    borderRadius: '0.45rem',
    fontFamily: 'Atkinson Hyperlegible, Arial, sans-serif',
  },
  elements: {
    rootBox: 'clerk-root',
    cardBox: 'clerk-card-box',
    card: 'clerk-card',
    header: 'clerk-header',
    formFieldLabel: 'clerk-field-label',
    formFieldInput: 'clerk-field-input',
    formButtonPrimary: 'clerk-primary-button',
    formFieldAction: 'clerk-field-action',
    footer: 'clerk-footer',
    footerActionLink: 'clerk-footer-link',
    dividerLine: 'clerk-divider-line',
    socialButtonsBlockButton: 'clerk-social-button',
    alert: 'clerk-alert',
  },
}
