import { localized } from '../../i18n'

const fr = {
  title: 'Politique de confidentialité',
  lead: 'Cette page décrit les renseignements traités par Phineas, une application interne de gestion de concession développée dans le cadre d’un projet scolaire.',
  back: 'Retour à la connexion',
  statusTitle: 'Information importante',
  statusBody: 'Cette version de la politique est une base de travail, pas une attestation de conformité. Avant un usage réel, l’organisation doit désigner son responsable de la protection des renseignements personnels et publier ses coordonnées, valider les fournisseurs et lieux d’hébergement, fixer les délais de conservation et approuver ses pratiques de gouvernance et de traitement des incidents.',
  sections: [
    {
      title: 'Renseignements traités',
      paragraphs: [
        'Selon les fonctions utilisées, l’application peut traiter les renseignements de compte et de profil (nom, adresse courriel, rôles et identifiants), les données des véhicules (dont les caractéristiques et identifiants saisis), les coordonnées et notes de suivi de clients, ainsi que les renseignements liés aux transactions et aux documents.',
        'La messagerie interne traite le contenu des messages, les participants, les dates d’envoi et l’état de lecture. Le stockage local du navigateur conserve la langue et l’état replié du menu; Clerk gère la session nécessaire à l’authentification.',
      ],
    },
    {
      title: 'Pourquoi ces renseignements sont utilisés',
      paragraphs: [
        'Ils servent à authentifier les membres de l’équipe, appliquer leurs permissions, gérer l’inventaire, les dossiers clients et les opérations, permettre les échanges internes et maintenir la sécurité et le fonctionnement du service.',
      ],
    },
    {
      title: 'Fournisseurs et hébergement',
      paragraphs: [
        'L’authentification est fournie par Clerk. Le code de déploiement héberge l’interface sur Cloudflare Pages et l’API sur Heroku. En production, l’API exige un stockage de documents compatible S3; le fournisseur et l’emplacement exacts de ce stockage et de la base de données doivent être confirmés par l’organisation avant tout usage réel.',
        'Les lieux de traitement et de conservation des fournisseurs, y compris tout transfert hors Québec ou hors Canada, doivent être vérifiés dans leurs paramètres et contrats. Cette page ne présume pas de ces emplacements.',
      ],
    },
    {
      title: 'Fonctions d’intelligence artificielle',
      paragraphs: [
        'La génération de textes d’annonce, l’assistant de recherche d’inventaire et la traduction automatique des descriptions de véhicules sont désactivés en production dans cette version. Le serveur du projet scolaire n’est pas maintenu en ligne; l’interface l’indique et n’envoie pas leurs demandes au serveur IA. La rédaction et la recherche classiques restent accessibles, et les descriptions demeurent visibles dans leur langue d’origine. Leur réactivation nécessitera une décision explicite de l’équipe et une validation préalable du traitement des renseignements.',
      ],
    },
    {
      title: 'Conservation et destruction',
      paragraphs: [
        'Le code ne définit pas de calendrier général de conservation pour les comptes, dossiers clients, véhicules, transactions, documents et messages. L’organisation doit déterminer et documenter les durées applicables, puis mettre en place la suppression ou l’anonymisation correspondante. Ne pas déduire une durée de conservation de cette page.',
      ],
    },
    {
      title: 'Mesures de protection',
      paragraphs: [
        'L’application exige une authentification, applique des permissions selon les rôles et redirige les connexions HTTP vers HTTPS. Le chiffrement au repos, les sauvegardes, les accès administratifs aux fournisseurs et les procédures internes doivent être vérifiés par l’organisation; cette page ne les certifie pas.',
      ],
    },
    {
      title: 'Demandes, plaintes et incidents',
      paragraphs: [
        'Pour demander l’accès à vos renseignements, leur rectification ou leur suppression, ou pour déposer une plainte, adressez-vous au responsable de la protection des renseignements personnels de l’organisation. Son nom et ses coordonnées doivent être ajoutés ici avant une utilisation réelle.',
        'L’organisation doit aussi maintenir une procédure de réception, d’évaluation, de consignation et de notification des incidents de confidentialité, ainsi qu’un registre approprié.',
      ],
    },
  ],
  contactTitle: 'Responsable de la protection des renseignements personnels',
  contactPending: 'À désigner par l’organisation — coordonnées à publier avant tout usage réel.',
  authority: 'Pour les renseignements officiels sur la Loi 25, consultez la Commission d’accès à l’information du Québec.',
}

const en: typeof fr = {
  title: 'Privacy policy',
  lead: 'This page describes the information processed by Phineas, an internal dealership-management application developed as part of a school project.',
  back: 'Back to sign in',
  statusTitle: 'Important information',
  statusBody: 'This policy is a working baseline, not a certification of compliance. Before real-world use, the organization must appoint its privacy officer and publish their contact details, verify providers and hosting locations, set retention periods, and approve its governance and incident-handling practices.',
  sections: [
    {
      title: 'Information processed',
      paragraphs: [
        'Depending on the features used, the application may process account and profile information (name, email address, roles, and identifiers), vehicle data (including entered characteristics and identifiers), customer contact details and follow-up notes, and information related to transactions and documents.',
        'Internal messaging processes message content, participants, send dates, and read status. Browser local storage keeps the selected language and collapsed-menu preference; Clerk manages the session needed for authentication.',
      ],
    },
    {
      title: 'Why information is used',
      paragraphs: [
        'Information is used to authenticate team members, apply permissions, manage inventory, customer records and operations, enable internal communication, and maintain service security and operation.',
      ],
    },
    {
      title: 'Providers and hosting',
      paragraphs: [
        'Authentication is provided by Clerk. The deployment configuration hosts the interface on Cloudflare Pages and the API on Heroku. In production, the API requires S3-compatible document storage; the organization must confirm the exact provider and location of that storage and the database before real-world use.',
        'Provider processing and storage locations, including any transfers outside Quebec or Canada, must be verified in provider settings and agreements. This page does not assume those locations.',
      ],
    },
    {
      title: 'Artificial intelligence features',
      paragraphs: [
        'AI listing generation, the inventory search assistant, and automatic vehicle-description translation are disabled in production in this version. The school project’s server is not kept online; the interface explains this and does not send requests to the AI server. Standard writing and inventory search remain available, and descriptions remain visible in their original language. Re-enabling these features requires an explicit team decision and prior review of the information processing.',
      ],
    },
    {
      title: 'Retention and destruction',
      paragraphs: [
        'The code does not define a general retention schedule for accounts, customer records, vehicles, transactions, documents, and messages. The organization must determine and document applicable periods, then implement the corresponding deletion or anonymization. Do not infer a retention period from this page.',
      ],
    },
    {
      title: 'Safeguards',
      paragraphs: [
        'The application requires authentication, applies role-based permissions, and redirects HTTP connections to HTTPS. At-rest encryption, backups, provider administrative access, and internal procedures must be verified by the organization; this page does not certify them.',
      ],
    },
    {
      title: 'Requests, complaints, and incidents',
      paragraphs: [
        'To request access to, correction of, or deletion of your information, or to file a complaint, contact the organization’s privacy officer. Their name and contact details must be added here before real-world use.',
        'The organization must also maintain a process to receive, assess, record, and notify privacy incidents, as well as an appropriate incident register.',
      ],
    },
  ],
  contactTitle: 'Privacy officer',
  contactPending: 'To be appointed by the organization — contact details must be published before real-world use.',
  authority: 'For official information about Quebec’s Law 25, consult the Commission d’accès à l’information du Québec.',
}

const es: typeof fr = {
  title: 'Política de privacidad',
  lead: 'Esta página describe la información tratada por Phineas, una aplicación interna de gestión de concesionarios desarrollada como proyecto escolar.',
  back: 'Volver al inicio de sesión',
  statusTitle: 'Información importante',
  statusBody: 'Esta política es una base de trabajo, no una certificación de cumplimiento. Antes de usarla en operaciones reales, la organización debe designar a su responsable de privacidad y publicar sus datos de contacto, verificar proveedores y ubicaciones de alojamiento, establecer plazos de conservación y aprobar sus prácticas de gobernanza y gestión de incidentes.',
  sections: [
    {
      title: 'Información tratada',
      paragraphs: [
        'Según las funciones utilizadas, la aplicación puede tratar información de cuenta y perfil (nombre, correo electrónico, roles e identificadores), datos de vehículos (incluidas las características e identificadores ingresados), datos de contacto y notas de seguimiento de clientes, e información relacionada con transacciones y documentos.',
        'La mensajería interna trata el contenido de los mensajes, los participantes, las fechas de envío y el estado de lectura. El almacenamiento local del navegador conserva el idioma y la preferencia del menú contraído; Clerk gestiona la sesión necesaria para la autenticación.',
      ],
    },
    {
      title: 'Finalidad del uso',
      paragraphs: [
        'La información se utiliza para autenticar a los miembros del equipo, aplicar permisos, gestionar inventario, expedientes de clientes y operaciones, permitir la comunicación interna y mantener la seguridad y el funcionamiento del servicio.',
      ],
    },
    {
      title: 'Proveedores y alojamiento',
      paragraphs: [
        'La autenticación la proporciona Clerk. La configuración de despliegue aloja la interfaz en Cloudflare Pages y la API en Heroku. En producción, la API requiere almacenamiento de documentos compatible con S3; la organización debe confirmar el proveedor y la ubicación exactos de ese almacenamiento y de la base de datos antes del uso real.',
        'Las ubicaciones de tratamiento y almacenamiento de los proveedores, incluidas las transferencias fuera de Quebec o Canadá, deben verificarse en sus ajustes y contratos. Esta página no presupone esas ubicaciones.',
      ],
    },
    {
      title: 'Funciones de inteligencia artificial',
      paragraphs: [
        'La generación de anuncios con IA, el asistente de búsqueda de inventario y la traducción automática de descripciones de vehículos están desactivados en producción en esta versión. El servidor del proyecto escolar no se mantiene en línea; la interfaz lo informa y no envía solicitudes al servidor de IA. La redacción y búsqueda habituales siguen disponibles, y las descripciones permanecen visibles en su idioma original. Para reactivar estas funciones se requiere una decisión explícita del equipo y una revisión previa del tratamiento de la información.',
      ],
    },
    {
      title: 'Conservación y destrucción',
      paragraphs: [
        'El código no define un calendario general de conservación para cuentas, expedientes de clientes, vehículos, transacciones, documentos y mensajes. La organización debe determinar y documentar los plazos aplicables e implementar la eliminación o anonimización correspondiente. No deduzca un plazo de conservación a partir de esta página.',
      ],
    },
    {
      title: 'Medidas de protección',
      paragraphs: [
        'La aplicación exige autenticación, aplica permisos por rol y redirige las conexiones HTTP a HTTPS. La organización debe verificar el cifrado en reposo, las copias de seguridad, los accesos administrativos de los proveedores y los procedimientos internos; esta página no los certifica.',
      ],
    },
    {
      title: 'Solicitudes, quejas e incidentes',
      paragraphs: [
        'Para solicitar acceso, rectificación o eliminación de su información, o presentar una queja, póngase en contacto con el responsable de privacidad de la organización. Su nombre y datos de contacto deben añadirse aquí antes del uso real.',
        'La organización también debe mantener un procedimiento para recibir, evaluar, registrar y notificar incidentes de privacidad, así como un registro adecuado.',
      ],
    },
  ],
  contactTitle: 'Responsable de privacidad',
  contactPending: 'Pendiente de designación por la organización — los datos de contacto deben publicarse antes del uso real.',
  authority: 'Para información oficial sobre la Ley 25 de Quebec, consulte la Commission d’accès à l’information du Québec.',
}

export const privacyMessages = localized({ fr, en, es })
