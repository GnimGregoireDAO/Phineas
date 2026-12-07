# Exploitation et validation des appels WebRTC

Le [ticket original](TICKET.md) définit les critères d’acceptation. Le [contrat OpenAPI](../api/openapi.yml) décrit les opérations REST.

## Architecture et signalisation

Le provider d’appels reste monté autour des routes authentifiées. Il utilise REST pour les transitions et le hub `/hubs/calling` pour les événements d’appel et la signalisation WebRTC. L’API vérifie l’utilisateur Clerk, l’éligibilité, la participation, la génération et la propriété du terminal. Le hub dérive l’expéditeur du contexte authentifié et publie le SDP et l’ICE dans le groupe privé du terminal distant.

Une offre et sa réponse partagent `negotiationId`. Le champ facultatif `screenStreamId` accompagne chaque SDP et identifie la piste vidéo issue du partage. Les messages sans partage portent une valeur nulle ou omettent le champ. Le navigateur applique cette métadonnée avec le SDP accepté. Les pistes audio, caméra et écran circulent via WebRTC. Les offres, réponses, candidats et identifiants de flux restent hors de la base.

Une seule session à la fois détient les réservations des deux participants. PostgreSQL conserve l’état de la session, les identifiants de conversation et de participants, les horodatages UTC, la durée et l’état de lecture des appels manqués. La récupération média peut déclencher une renégociation ICE puis une nouvelle génération autorisée. Un heartbeat signale les médias connectés. Les délais serveur expirent les sessions et libèrent les réservations abandonnées. Faire approuver la politique de conservation et de suppression des métadonnées avant de configurer toute purge.

Les erreurs REST `calling.not_found` (404), `calling.access_denied` (403), `calling.conflict` (409), `calling.expired` (409) et `calling.rate_limited` (429) suivent le format de problèmes de l’API. Le hub refuse la signalisation d’un terminal qui n’a pas rejoint son groupe ou dont la génération a expiré. La limite de signalisation s’applique au compte authentifié et est partagée entre ses onglets.

## STUN et TURN

- Le frontend utilise le STUN de développement par défaut. La variable de compilation `VITE_CALLING_STUN_URLS` accepte une liste d’URL `stun:` séparées par des virgules. Une connexion STUN seule peut échouer lorsque les deux réseaux bloquent la connexion directe.
- Configurer les URL TURN côté API avec `Calling__Turn__Urls__0` et les index suivants. Utiliser `Calling__Turn__SharedSecret` dans le gestionnaire de secrets de l’API et fournir la même valeur à coturn via sa configuration sécurisée. L’API accepte `Calling__Turn__CredentialLifetimeSeconds` entre 120 et 3600, avec 600 secondes par défaut. Éviter les secrets dans les fichiers versionnés et les variables `VITE_`.
- Configurer coturn en mode secret partagé, avec un domaine, des certificats valides pour `turns:`, des quotas, une politique d’adresses de destination et des ports de relais compatibles avec les réseaux ciblés. Le service génère les informations d’accès temporaires suivant le mécanisme documenté par coturn. [Documentation coturn](https://github.com/coturn/coturn/blob/master/README.turnserver)
- `POST /api/v1/calls/{callId}/ice-servers` vérifie le terminal et la génération d’appel et renvoie les informations temporaires sans cache. Une réponse 204 indique une configuration sans relais. Le navigateur demande de nouveaux identifiants avant expiration et lors de la création d’un nouveau pair. Les journaux doivent exclure les identifiants temporaires, SDP, ICE et données média.

## Vérifications en navigateur

Utiliser deux comptes Clerk actifs dans deux profils de navigateur et une conversation privée. Exécuter sur les navigateurs de bureau ciblés et vérifier l’interface et les permissions sur les navigateurs mobiles. La capture d’écran dépend de la disponibilité de `getDisplayMedia` et de la permission du navigateur.

1. Appeler depuis la conversation en audio puis en vidéo. Vérifier acceptation, refus, annulation, expiration, sonneries et réception sur une autre page. Vérifier qu’un deuxième onglet ne peut pas accepter une seconde fois.
2. Couper puis réactiver le micro et la caméra. Activer la caméra dans un appel audio. Refuser les permissions et vérifier la remontée de l’erreur et la libération des appareils.
3. Partager successivement depuis chacun des deux postes. Vérifier que la caméra et l’écran sont visibles séparément, puis arrêter le partage depuis Phineas et depuis le navigateur. Terminer l’appel pendant un partage.
4. Naviguer pendant l’appel, déplacer la fenêtre puis passer entre les tailles normale, agrandie et réduite. Pendant un partage, alterner entre « Vidéo » et « Partage d’écran » et vérifier que l’audio distant continue. Arrêter le partage depuis le poste distant et vérifier le retour à la vidéo. Vérifier la durée calculée depuis l’établissement des médias, la déconnexion, les états d’historique, le rappel et la persistance de la lecture des appels manqués.
5. Couper séparément SignalR et le chemin média. Vérifier la continuité pendant une coupure de signalisation, la récupération après une coupure média et la libération des réservations après expiration. Vérifier une offre simultanée et des candidats ICE retardés.
6. Depuis des réseaux distincts et restrictifs, vérifier que la paire ICE sélectionnée utilise un candidat de type `relay` et que l’audio, la caméra, l’écran et la reconnexion fonctionnent. Consigner le résultat avant toute mise en production.
7. Vérifier l’isolement des autres conversations et la régression de la messagerie et des notifications de statut des véhicules.
