# Class Diagram — Phineas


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
        +string ClerkUserId
        +string Email
        +string DisplayName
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
    FinancingTransaction "1" *-- "1..*" Installment : installment schedule

    Document <|-- PdfDocument
    Document <|-- ImageDocument

    Client "1" -- "0..*" Transaction : acheteur
    Vehicle "1" -- "0..*" Transaction : véhicule vendu
    AppUser "1" -- "0..*" Transaction : created by
    AppUser "0..1" -- "0..*" Transaction : decision made by
    AppUser "0..*" -- "0..*" Role : assigned roles
    Vehicle "1" -- "0..*" Announcement : annonce du véhicule
    AppUser "1" -- "0..*" Announcement : created by

    Client "0..1" -- "0..*" Document : client file
    Vehicle "0..1" -- "0..*" Document : vehicle file
    Transaction "0..1" -- "0..*" Document : transaction file

    Vehicle "1" -- "0..*" VehicleStatusHistory : status history
    AppUser "1" -- "0..*" VehicleStatusHistory : changed by
    Document "1" -- "0..*" DocumentAccessLog : access log
    AppUser "1" -- "0..*" DocumentAccessLog : accessed by
```

## Represented Rules

- `Transaction` is abstract. Every transaction is either a `DirectTransaction` or a `FinancingTransaction`.
- A financing transaction has one or more installments; a direct transaction has no payment schedule.
- `Document` is abstract and has one concrete type: `PdfDocument` or `ImageDocument`.
- A transaction concerns one client and one vehicle. A client or vehicle can appear in multiple transactions over time.
- A transaction is created by a user and may be approved or rejected by an authorized user, typically the F&A Director.
- A document can be linked to a client, vehicle, or transaction file. At least one association must be validated by the database and domain.
- Financing installments, interest rate, term, and down payment must follow business rules to be specified.
- `Role` represents an RBAC role assigned to an `AppUser`; roles are not user subclasses.

## To Confirm Before Implementation

1. Which direct payment methods are allowed and the exact meaning of `PaidAt`.
2. The business rules and schedule for generating financing installments.
3. Allowed image formats (for example, JPG and PNG), maximum size, and file validation.
4. Which documents are sensitive and which roles may access them.
5. Whether a user can have one role or multiple roles.
