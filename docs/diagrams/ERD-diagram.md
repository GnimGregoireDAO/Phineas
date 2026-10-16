# Diagramme entité-association (ERD) — Phineas

> Cet ERD traduit le [diagramme de classes choisi](./class-diagram.md) en tables relationnelles. L'héritage est représenté par une table pour la classe de base et une table par sous-classe (stratégie « table par type »). Les entités et contraintes sont une proposition à valider avant l'implémentation.

```mermaid
erDiagram
    VEHICLE {
        uuid id PK
        string make
        string model
        int year
        int mileage
        string status
        string qr_code UK
    }

    CLIENT {
        uuid id PK
        string name
        string email
        string phone
    }

    APP_USER {
        uuid id PK
        string email UK
        boolean is_active
    }

    ROLE {
        uuid id PK
        string name UK
    }

    APP_USER_ROLE {
        uuid app_user_id PK, FK
        uuid role_id PK, FK
    }

    ANNOUNCEMENT {
        uuid id PK
        uuid vehicle_id FK
        uuid created_by_user_id FK
        string title
        string description
        string status
        datetime created_at
        datetime published_at
    }

    SALE_TRANSACTION {
        uuid id PK
        uuid client_id FK
        uuid vehicle_id FK
        uuid created_by_user_id FK
        uuid decided_by_user_id FK
        decimal total_amount
        string status
        datetime created_at
        datetime decision_at
        string rejection_reason
    }

    DIRECT_TRANSACTION {
        uuid transaction_id PK, FK
        string payment_method
        datetime paid_at
    }

    FINANCING_TRANSACTION {
        uuid transaction_id PK, FK
        decimal down_payment
        int term_months
        decimal interest_rate
        string lender
    }

    INSTALLMENT {
        uuid id PK
        uuid financing_transaction_id FK
        int number
        decimal amount
        datetime due_at
        datetime paid_at
    }

    DOCUMENT {
        uuid id PK
        uuid client_id FK
        uuid vehicle_id FK
        uuid transaction_id FK
        string file_name
        string storage_key
        boolean is_sensitive
        datetime uploaded_at
    }

    PDF_DOCUMENT {
        uuid document_id PK, FK
        int page_count
    }

    IMAGE_DOCUMENT {
        uuid document_id PK, FK
        int width
        int height
    }

    VEHICLE_STATUS_HISTORY {
        uuid id PK
        uuid vehicle_id FK
        uuid changed_by_user_id FK
        string previous_status
        string new_status
        datetime changed_at
    }

    DOCUMENT_ACCESS_LOG {
        uuid id PK
        uuid document_id FK
        uuid accessed_by_user_id FK
        datetime accessed_at
        string action
    }

    CLIENT ||--o{ SALE_TRANSACTION : "acheteur"
    VEHICLE ||--o{ SALE_TRANSACTION : "véhicule vendu"
    APP_USER ||--o{ SALE_TRANSACTION : "créée par"
    APP_USER o|--o{ SALE_TRANSACTION : "décision prise par"

    SALE_TRANSACTION ||--o| DIRECT_TRANSACTION : "détails paiement direct"
    SALE_TRANSACTION ||--o| FINANCING_TRANSACTION : "détails financement"
    FINANCING_TRANSACTION ||--|{ INSTALLMENT : "échéancier"

    VEHICLE ||--o{ ANNOUNCEMENT : "annonces"
    APP_USER ||--o{ ANNOUNCEMENT : "créées par"

    CLIENT o|--o{ DOCUMENT : "dossier client"
    VEHICLE o|--o{ DOCUMENT : "dossier véhicule"
    SALE_TRANSACTION o|--o{ DOCUMENT : "dossier transaction"
    DOCUMENT ||--o| PDF_DOCUMENT : "détails PDF"
    DOCUMENT ||--o| IMAGE_DOCUMENT : "détails image"

    APP_USER ||--o{ APP_USER_ROLE : "affectations de rôle"
    ROLE ||--o{ APP_USER_ROLE : "affectations utilisateur"

    VEHICLE ||--o{ VEHICLE_STATUS_HISTORY : "historique d'état"
    APP_USER ||--o{ VEHICLE_STATUS_HISTORY : "modifications"
    DOCUMENT ||--o{ DOCUMENT_ACCESS_LOG : "accès"
    APP_USER ||--o{ DOCUMENT_ACCESS_LOG : "consultations"
```

## Lecture et contraintes à prévoir

- `SALE_TRANSACTION` contient les attributs communs à la classe abstraite `Transaction`. `DIRECT_TRANSACTION` et `FINANCING_TRANSACTION` ont une clé primaire qui est aussi une clé étrangère vers cette table.
- Chaque transaction doit correspondre à **un seul** des deux sous-types. La relation affichée rend les sous-types facultatifs au niveau SQL; il faudra assurer leur exclusivité et leur présence par validation métier ou contrainte dédiée.
- Chaque financement comporte au moins un versement. Une contrainte `UNIQUE (financing_transaction_id, number)` évite de répéter le numéro d'un versement dans le même échéancier.
- `DOCUMENT` porte les attributs communs; `PDF_DOCUMENT` et `IMAGE_DOCUMENT` portent les attributs spécifiques. Chaque document doit appartenir à un seul de ces sous-types.
- Les clés étrangères facultatives `client_id`, `vehicle_id` et `transaction_id` permettent de rattacher le document à un ou plusieurs dossiers. Ajouter une contrainte pour exiger qu'au moins une de ces clés soit renseignée.
- `APP_USER_ROLE` matérialise la relation plusieurs-à-plusieurs entre utilisateurs et rôles; sa clé primaire composée empêche les affectations en double.
- Les statuts sont stockés ici sous forme de chaînes. Une implémentation peut les contraindre par des `CHECK` ou les représenter par des énumérations selon les choix d'EF Core.
- `qr_code`, l'adresse courriel de `APP_USER`, le nom de `ROLE` et le numéro de versement dans son financement devraient être uniques.
- Les types et précisions SQL (`uuid`, `datetime`, `decimal`) sont indicatifs; ils devront être adaptés au moteur de base de données et aux conventions EF Core retenus.
