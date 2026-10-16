# Diagramme de classes — Phineas


```mermaid
classDiagram
    class Vehicle {
        +Guid Id
        +string Make
        +string Model
        +int Year
        +int Mileage
        +VehicleStatus Status
        +string QrCode
    }

    class Client {
        +Guid Id
        +string Name
        +string Email
        +string Phone
    }

    class Announcement {
        +Guid Id
        +string Title
        +string Description
        +AnnouncementStatus Status
        +DateTime CreatedAt
        +DateTime? PublishedAt
    }

    class AppUser {
        +Guid Id
        +string Email
        +bool IsActive
    }

    class Role {
        +string Name
    }

    class Transaction {
        <<abstract>>
        +Guid Id
        +decimal TotalAmount
        +TransactionStatus Status
        +DateTime CreatedAt
        +DateTime? DecisionAt
        +string? RejectionReason
    }

    class DirectTransaction {
        +string PaymentMethod
        +DateTime PaidAt
    }

    class FinancingTransaction {
        +decimal DownPayment
        +int TermMonths
        +decimal InterestRate
        +string? Lender
    }

    class Installment {
        +Guid Id
        +int Number
        +decimal Amount
        +DateTime DueAt
        +DateTime? PaidAt
    }

    class Document {
        <<abstract>>
        +Guid Id
        +string FileName
        +string StorageKey
        +bool IsSensitive
        +DateTime UploadedAt
    }

    class PdfDocument {
        +int? PageCount
    }

    class ImageDocument {
        +int? Width
        +int? Height
    }

    class VehicleStatusHistory {
        +Guid Id
        +VehicleStatus PreviousStatus
        +VehicleStatus NewStatus
        +DateTime ChangedAt
    }

    class DocumentAccessLog {
        +Guid Id
        +DateTime AccessedAt
        +string Action
    }

    class TransactionStatus {
        <<enumeration>>
        Pending
        Approved
        Rejected
    }

    class AnnouncementStatus {
        <<enumeration>>
        Draft
        Published
        Archived
    }

    class VehicleStatus {
        <<enumeration>>
        InInspection
        Cleaning
        Available
        Reserved
        Sold
    }


    Transaction <|-- DirectTransaction
    Transaction <|-- FinancingTransaction
    FinancingTransaction "1" *-- "1..*" Installment : échéancier

    Document <|-- PdfDocument
    Document <|-- ImageDocument

    Client "1" -- "0..*" Transaction : acheteur
    Vehicle "1" -- "0..*" Transaction : véhicule vendu
    AppUser "1" -- "0..*" Transaction : créé par
    AppUser "0..1" -- "0..*" Transaction : décision prise par
    AppUser "0..*" -- "0..*" Role : possède
    Vehicle "1" -- "0..*" Announcement : annonce du véhicule
    AppUser "1" -- "0..*" Announcement : créée par

    Client "0..1" -- "0..*" Document : dossier client
    Vehicle "0..1" -- "0..*" Document : dossier véhicule
    Transaction "0..1" -- "0..*" Document : dossier transaction

    Vehicle "1" -- "0..*" VehicleStatusHistory : historique d'état
    AppUser "1" -- "0..*" VehicleStatusHistory : modifié par
    Document "1" -- "0..*" DocumentAccessLog : journal d'accès
    AppUser "1" -- "0..*" DocumentAccessLog : consulté par
```

## Règles représentées

- `Transaction` est abstraite. Toute transaction est soit une `DirectTransaction`, soit une `FinancingTransaction`.
- Un financement possède un ou plusieurs versements (`Installment`); un paiement direct n'a pas d'échéancier.
- `Document` est abstraite et possède un type concret : `PdfDocument` ou `ImageDocument`.
- Une transaction concerne un client et un véhicule. Un client ou un véhicule peut apparaître dans plusieurs transactions au fil du temps.
- Une transaction est créée par un utilisateur et peut être approuvée ou rejetée par un utilisateur autorisé, généralement le Directeur F&A.
- Un document peut être rattaché à un dossier client, véhicule ou transaction. Il faut valider en base et dans le domaine qu'au moins une association est présente.
- Les versements, le taux, la durée et le montant d'acompte du financement doivent respecter des règles métier à préciser (calcul des intérêts, fréquence, montants et échéances).
- `Role` correspond au rôle RBAC attribué à un `AppUser` (Directeur, Conseiller aux ventes ou Mécanicien/Préparateur); ce ne sont pas des sous-classes d'utilisateur.

## À confirmer avant l'implémentation

1. Les types de paiement direct permis et la signification exacte de `PaidAt`.
2. Les règles et le calendrier de génération des versements de financement.
3. Les formats d'image autorisés (par exemple JPG et PNG), la taille maximale et la validation des fichiers.
4. Les documents qui sont sensibles et les rôles autorisés à les consulter.
5. Si un utilisateur peut avoir plusieurs rôles ou un seul.
