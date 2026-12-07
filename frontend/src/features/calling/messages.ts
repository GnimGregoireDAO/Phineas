import { localized } from '../../i18n'
import type { CallStatus, CallType } from './types'

interface CallingMessages {
  title: string
  incoming: string
  outgoing: string
  accept: string
  decline: string
  cancel: string
  end: string
  mute: string
  unmute: string
  cameraOn: string
  cameraOff: string
  share: string
  stopSharing: string
  minimize: string
  expand: string
  normalSize: string
  restore: string
  view: string
  videoView: string
  screenView: string
  move: string
  localVideo: string
  remoteVideo: string
  localScreen: string
  remoteScreen: string
  signaling: string
  recover: string
  failed: string
  callAgain: string
  markRead: string
  historyError: string
  olderCalls: string
  dismiss: string
  type: Record<CallType, string>
  status: Record<CallStatus, string>
}

export const callingMessages = localized<CallingMessages>({
  fr: {
    title: 'Appel', incoming: 'Appel entrant', outgoing: 'Appel sortant',
    accept: 'Accepter', decline: 'Refuser', cancel: 'Annuler', end: 'Raccrocher',
    mute: 'Couper le micro', unmute: 'Activer le micro',
    cameraOn: 'Activer la caméra', cameraOff: 'Couper la caméra',
    share: 'Partager l’écran', stopSharing: 'Arrêter le partage', minimize: 'Réduire', expand: 'Agrandir',
    normalSize: 'Taille normale', restore: 'Rétablir la fenêtre', view: 'Mode de visionnement',
    videoView: 'Vidéo', screenView: 'Partage d’écran',
    move: 'Déplacer la fenêtre', localVideo: 'Votre caméra', remoteVideo: 'Caméra distante',
    localScreen: 'Votre écran partagé', remoteScreen: 'Écran distant',
    signaling: 'Signalisation interrompue', recover: 'Reconnecter', failed: 'L’opération a échoué.',
    callAgain: 'Rappeler', markRead: 'Marquer comme lu',
    historyError: 'Impossible de charger les appels.', olderCalls: 'Appels plus anciens', dismiss: 'Fermer',
    type: { Audio: 'Appel audio', Video: 'Appel vidéo' },
    status: {
      Ringing: 'Sonnerie', Connecting: 'Connexion', Active: 'En cours', Reconnecting: 'Reconnexion',
      Completed: 'Terminé', Missed: 'Manqué', Declined: 'Refusé', Cancelled: 'Annulé', Failed: 'Échoué',
    },
  },
  en: {
    title: 'Call', incoming: 'Incoming call', outgoing: 'Outgoing call',
    accept: 'Accept', decline: 'Decline', cancel: 'Cancel', end: 'Hang up',
    mute: 'Mute microphone', unmute: 'Unmute microphone',
    cameraOn: 'Turn camera on', cameraOff: 'Turn camera off',
    share: 'Share screen', stopSharing: 'Stop sharing', minimize: 'Minimize', expand: 'Expand',
    normalSize: 'Normal size', restore: 'Restore window', view: 'Viewing mode',
    videoView: 'Video', screenView: 'Screen share',
    move: 'Move call window', localVideo: 'Your camera', remoteVideo: 'Remote camera',
    localScreen: 'Your shared screen', remoteScreen: 'Remote screen',
    signaling: 'Signaling interrupted', recover: 'Reconnect', failed: 'The operation failed.',
    callAgain: 'Call back', markRead: 'Mark as read',
    historyError: 'Could not load calls.', olderCalls: 'Older calls', dismiss: 'Dismiss',
    type: { Audio: 'Audio call', Video: 'Video call' },
    status: {
      Ringing: 'Ringing', Connecting: 'Connecting', Active: 'Active', Reconnecting: 'Reconnecting',
      Completed: 'Completed', Missed: 'Missed', Declined: 'Declined', Cancelled: 'Cancelled', Failed: 'Failed',
    },
  },
  es: {
    title: 'Llamada', incoming: 'Llamada entrante', outgoing: 'Llamada saliente',
    accept: 'Aceptar', decline: 'Rechazar', cancel: 'Cancelar', end: 'Colgar',
    mute: 'Silenciar micrófono', unmute: 'Activar micrófono',
    cameraOn: 'Activar cámara', cameraOff: 'Desactivar cámara',
    share: 'Compartir pantalla', stopSharing: 'Dejar de compartir', minimize: 'Minimizar', expand: 'Ampliar',
    normalSize: 'Tamaño normal', restore: 'Restaurar ventana', view: 'Modo de visualización',
    videoView: 'Vídeo', screenView: 'Pantalla compartida',
    move: 'Mover ventana', localVideo: 'Tu cámara', remoteVideo: 'Cámara remota',
    localScreen: 'Tu pantalla compartida', remoteScreen: 'Pantalla remota',
    signaling: 'Señalización interrumpida', recover: 'Reconectar', failed: 'La operación falló.',
    callAgain: 'Volver a llamar', markRead: 'Marcar como leído',
    historyError: 'No se pudieron cargar las llamadas.', olderCalls: 'Llamadas anteriores', dismiss: 'Cerrar',
    type: { Audio: 'Llamada de audio', Video: 'Videollamada' },
    status: {
      Ringing: 'Sonando', Connecting: 'Conectando', Active: 'En curso', Reconnecting: 'Reconectando',
      Completed: 'Terminada', Missed: 'Perdida', Declined: 'Rechazada', Cancelled: 'Cancelada', Failed: 'Fallida',
    },
  },
})
