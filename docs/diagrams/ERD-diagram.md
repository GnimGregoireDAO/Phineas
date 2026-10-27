# Entity-Relationship Diagram (ERD) — Phineas

> This ERD translates the [selected class diagram](./class-diagram.md) into relational tables. Inheritance is represented by one table for the base class and one table per subclass (table-per-type strategy). Entities and constraints remain subject to validation.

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
        string clerk_user_id UK
        string email UK
        string display_name
        boolean is_active
    }

    ROLE {
        string name PK
    }

    APP_USER_ROLE {
        uuid app_user_id PK, FK
        string role_name PK, FK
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

## Notes and Constraints to Consider

- `SALE_TRANSACTION` contains the shared attributes of the abstract `Transaction` class. `DIRECT_TRANSACTION` and `FINANCING_TRANSACTION` use a primary key that is also a foreign key to this table.
- Every transaction must belong to **exactly one** of the two subtypes. The diagram shows optional subtype rows at the SQL level; exclusivity and presence must be enforced by business validation or a dedicated constraint.
- Every financing transaction has at least one installment. A `UNIQUE (financing_transaction_id, number)` constraint prevents duplicate installment numbers within a schedule.
- `DOCUMENT` contains shared attributes; `PDF_DOCUMENT` and `IMAGE_DOCUMENT` contain subtype-specific attributes. Every document must belong to exactly one subtype.
- Optional `client_id`, `vehicle_id`, and `transaction_id` foreign keys link a document to one or more records. A constraint should require at least one of these foreign keys.
- `APP_USER_ROLE` represents the many-to-many relationship between users and roles; its composite primary key prevents duplicate assignments.
- Statuses are stored as strings here. An implementation may constrain them with `CHECK` constraints or represent them as enums, depending on EF Core configuration.
- `qr_code`, the `APP_USER` email, the `ROLE` name, and installment number within a financing schedule should be unique.
- SQL types and precision (`uuid`, `datetime`, `decimal`) are indicative and must be adapted to the selected database engine and EF Core conventions.
