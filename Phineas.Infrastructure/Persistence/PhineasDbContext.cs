using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;

namespace Phineas.Infrastructure.Persistence;

public sealed class PhineasDbContext(DbContextOptions<PhineasDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<DirectTransaction> DirectTransactions => Set<DirectTransaction>();
    public DbSet<FinancingTransaction> FinancingTransactions => Set<FinancingTransaction>();
    public DbSet<Installment> Installments => Set<Installment>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<PdfDocument> PdfDocuments => Set<PdfDocument>();
    public DbSet<ImageDocument> ImageDocuments => Set<ImageDocument>();
    public DbSet<VehicleStatusHistory> VehicleStatusHistory => Set<VehicleStatusHistory>();
    public DbSet<VehicleDefect> VehicleDefects => Set<VehicleDefect>();
    public DbSet<Site> Sites => Set<Site>();
    public DbSet<VehicleMake> VehicleMakes => Set<VehicleMake>();
    public DbSet<VehicleModel> VehicleModels => Set<VehicleModel>();
    public DbSet<DocumentAccessLog> DocumentAccessLogs => Set<DocumentAccessLog>();
    public DbSet<VehicleLocationHistory> VehicleLocationHistory => Set<VehicleLocationHistory>();
    public DbSet<VehicleDescriptionTranslation> VehicleDescriptionTranslations => Set<VehicleDescriptionTranslation>();
    public DbSet<AssistantAuditEvent> AssistantAuditEvents => Set<AssistantAuditEvent>();
    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<Message> Messages => Set<Message>();

    public DbSet<ConversationReadState> ConversationReadStates
        => Set<ConversationReadState>();

    public DbSet<CallSession> CallSessions
        => Set<CallSession>();

    public DbSet<ActiveCallReservation> ActiveCallReservations
        => Set<ActiveCallReservation>();

    public DbSet<CallInvitationAttempt> CallInvitationAttempts
        => Set<CallInvitationAttempt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureUsers(modelBuilder);
        ConfigureRoles(modelBuilder);
        ConfigureVehicles(modelBuilder);
        ConfigureClients(modelBuilder);
        ConfigureAnnouncements(modelBuilder);
        ConfigureTransactions(modelBuilder);
        ConfigureInstallments(modelBuilder);
        ConfigureDocuments(modelBuilder);
        ConfigureVehicleStatusHistory(modelBuilder);
        ConfigureVehicleDefects(modelBuilder);
        ConfigureVehicleReferenceData(modelBuilder);
        ConfigureSites(modelBuilder);
        ConfigureVehicleLocations(modelBuilder);
        ConfigureDocumentAccessLogs(modelBuilder);
        ConfigureVehicleDescriptionTranslations(modelBuilder);
        ConfigureAssistantAuditEvents(modelBuilder);
        ConfigureConversations(modelBuilder);
        ConfigureMessages(modelBuilder);
        ConfigureConversationReadStates(modelBuilder);
        ConfigureCallSessions(modelBuilder);
        ConfigureActiveCallReservations(modelBuilder);
        ConfigureCallInvitationAttempts(modelBuilder);
    }

    private static void ConfigureUsers(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<AppUser>();
        entity.ToTable("app_users");
        entity.HasKey(user => user.Id);
        entity.Property(user => user.ClerkUserId).HasMaxLength(256).IsRequired();
        entity.Property(user => user.Email).HasMaxLength(320).IsRequired();
        entity.Property(user => user.DisplayName).HasMaxLength(200).IsRequired();
        entity.HasIndex(user => user.ClerkUserId)
            .IsUnique()
            .HasDatabaseName("ix_app_users_clerk_user_id");
        entity.HasIndex(user => user.Email)
            .IsUnique()
            .HasDatabaseName("ix_app_users_email");
    }

    private static void ConfigureRoles(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Role>();
        entity.ToTable("roles");
        entity.HasKey(role => role.Name);
        entity.Property(role => role.Name).HasMaxLength(64);
        entity.HasData(
            new Role { Name = UserRoleNames.Director },
            new Role { Name = UserRoleNames.SalesAdvisor },
            new Role { Name = UserRoleNames.MechanicPreparer });

        modelBuilder.Entity<AppUser>()
            .HasMany(user => user.Roles)
            .WithMany(role => role.Users)
            .UsingEntity(
                "app_user_roles",
                join => join.HasOne(typeof(Role)).WithMany().HasForeignKey("role_name")
                    .HasPrincipalKey(nameof(Role.Name)).OnDelete(DeleteBehavior.Cascade),
                join => join.HasOne(typeof(AppUser)).WithMany().HasForeignKey("app_user_id")
                    .HasPrincipalKey(nameof(AppUser.Id)).OnDelete(DeleteBehavior.Cascade),
                join =>
                {
                    join.ToTable("app_user_roles");
                    join.HasKey("app_user_id", "role_name");
                });
    }

    private static void ConfigureVehicles(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Vehicle>();
        entity.ToTable("vehicles", table =>
        {
            table.HasCheckConstraint("ck_vehicles_year", "year BETWEEN 1886 AND 2200");
            table.HasCheckConstraint("ck_vehicles_mileage", "mileage >= 0");
        });
        entity.HasKey(vehicle => vehicle.Id);
        entity.Property(vehicle => vehicle.Make).HasMaxLength(100).IsRequired();
        entity.Property(vehicle => vehicle.Model).HasMaxLength(100).IsRequired();
        entity.Property(vehicle => vehicle.QrCode).HasMaxLength(256).IsRequired();
        entity.Property(vehicle => vehicle.Status).HasConversion<string>().HasMaxLength(32);
        entity.HasIndex(vehicle => vehicle.QrCode).IsUnique();
        entity.Property(v => v.Vin).HasMaxLength(17);
        entity.Property(v => v.Color).HasMaxLength(50);
        entity.Property(v => v.Description).HasMaxLength(2000);
        entity.HasIndex(v => v.Vin).IsUnique().HasDatabaseName("ix_vehicles_vin").HasFilter("vin IS NOT NULL");
        entity.HasIndex(v => v.Status).HasDatabaseName("ix_vehicles_status");
        // Optimistic concurrency: a concurrent update fails instead of silently overwriting.
        entity.Property<uint>("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken();
    }

    private static void ConfigureClients(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Client>();
        entity.ToTable("clients");
        entity.HasKey(client => client.Id);
        entity.Property(client => client.Name).HasMaxLength(200).IsRequired();
        entity.Property(client => client.Email).HasMaxLength(254).IsRequired();
        entity.Property(client => client.Phone).HasMaxLength(30);
        entity.Property(client => client.Address).HasMaxLength(500);
        entity.HasIndex(client => client.Email).IsUnique().HasDatabaseName("ix_clients_email");
        entity.HasIndex(client => client.Name).HasDatabaseName("ix_clients_name");
    }
    private static void ConfigureAnnouncements(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Announcement>();
        entity.ToTable("announcements");
        entity.HasKey(announcement => announcement.Id);
        entity.Property(announcement => announcement.Title).HasMaxLength(200).IsRequired();
        entity.Property(announcement => announcement.Description).HasMaxLength(5000).IsRequired();
        entity.Property(announcement => announcement.Status).HasConversion<string>().HasMaxLength(32);
        entity.HasOne(announcement => announcement.Vehicle)
            .WithMany(vehicle => vehicle.Announcements)
            .HasForeignKey(announcement => announcement.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(announcement => announcement.CreatedByUser)
            .WithMany(user => user.Announcements)
            .HasForeignKey(announcement => announcement.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureTransactions(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Transaction>();
        entity.UseTptMappingStrategy();
        entity.ToTable("transactions");
        entity.HasKey(transaction => transaction.Id);
        entity.Property(transaction => transaction.TotalAmount).HasPrecision(18, 2);
        entity.Property(transaction => transaction.Status).HasConversion<string>().HasMaxLength(32);
        entity.Property(transaction => transaction.RejectionReason).HasMaxLength(2000);
        entity.HasIndex(transaction => transaction.VehicleId)
            .HasDatabaseName("ix_transactions_vehicle_pending")
            .IsUnique()
            .HasFilter("status = 'Pending'");
        entity.HasOne(transaction => transaction.Client)
            .WithMany(client => client.Transactions)
            .HasForeignKey(transaction => transaction.ClientId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(transaction => transaction.Vehicle)
            .WithMany(vehicle => vehicle.Transactions)
            .HasForeignKey(transaction => transaction.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(transaction => transaction.CreatedByUser)
            .WithMany(user => user.CreatedTransactions)
            .HasForeignKey(transaction => transaction.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(transaction => transaction.DecidedByUser)
            .WithMany(user => user.DecidedTransactions)
            .HasForeignKey(transaction => transaction.DecidedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        var descriptionTranslation = modelBuilder.Entity<VehicleDescriptionTranslation>();
        descriptionTranslation.ToTable("vehicle_description_translations");
        descriptionTranslation.HasKey(translation => translation.Id);
        descriptionTranslation.Property(translation => translation.Language).HasMaxLength(2).IsRequired();
        descriptionTranslation.Property(translation => translation.SourceHash).HasMaxLength(64).IsRequired();
        descriptionTranslation.Property(translation => translation.Text).HasMaxLength(4000).IsRequired();
        descriptionTranslation.HasIndex(translation => new { translation.VehicleId, translation.Language })
            .IsUnique()
            .HasDatabaseName("ux_vehicle_description_translations_vehicle_language");
        descriptionTranslation.HasOne(translation => translation.Vehicle)
            .WithMany()
            .HasForeignKey(translation => translation.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);

        var direct = modelBuilder.Entity<DirectTransaction>();
        direct.ToTable("direct_transactions");
        direct.Property(transaction => transaction.PaymentMethod).HasMaxLength(32).IsRequired();
        direct.Property(transaction => transaction.StripePaymentIntentId).HasMaxLength(255);
        direct.HasIndex(transaction => transaction.StripePaymentIntentId)
            .HasDatabaseName("ix_direct_transactions_stripe_payment_intent_id")
            .IsUnique()
            .HasFilter("stripe_payment_intent_id IS NOT NULL");

        var financing = modelBuilder.Entity<FinancingTransaction>();
        financing.ToTable("financing_transactions", table =>
        {
            table.HasCheckConstraint("ck_financing_transactions_term_months", "term_months > 0");
            table.HasCheckConstraint(
                "ck_financing_transactions_interest_rate",
                "interest_rate >= 0 AND interest_rate <= 100");
        });
        financing.Property(transaction => transaction.DownPayment).HasPrecision(18, 2);
        financing.Property(transaction => transaction.InterestRate).HasPrecision(7, 4);
        financing.Property(transaction => transaction.Lender).HasMaxLength(200);
    }

    private static void ConfigureInstallments(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Installment>();
        entity.ToTable("installments", table =>
        {
            table.HasCheckConstraint("ck_installments_number", "number > 0");
        });
        entity.HasKey(installment => installment.Id);
        entity.Property(installment => installment.Amount).HasPrecision(18, 2);
        entity.HasIndex(installment => new { installment.FinancingTransactionId, installment.Number })
            .IsUnique();
        entity.HasOne(installment => installment.FinancingTransaction)
            .WithMany(transaction => transaction.Installments)
            .HasForeignKey(installment => installment.FinancingTransactionId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureDocuments(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Document>();
        entity.UseTptMappingStrategy();
        entity.ToTable(
            "documents",
            table => table.HasCheckConstraint(
                "ck_documents_has_parent",
                "client_id IS NOT NULL OR vehicle_id IS NOT NULL OR transaction_id IS NOT NULL"));
        entity.HasKey(document => document.Id);
        entity.Property(document => document.FileName).HasMaxLength(255).IsRequired();
        entity.Property(document => document.StorageKey).HasMaxLength(1024).IsRequired();
        entity.Property(document => document.ContentType).HasMaxLength(100).IsRequired();
        entity.HasOne(document => document.Client)
            .WithMany(client => client.Documents)
            .HasForeignKey(document => document.ClientId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(document => document.Vehicle)
            .WithMany(vehicle => vehicle.Documents)
            .HasForeignKey(document => document.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(document => document.Transaction)
            .WithMany(transaction => transaction.Documents)
            .HasForeignKey(document => document.TransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        var pdf = modelBuilder.Entity<PdfDocument>();
        pdf.ToTable("pdf_documents", table =>
        {
            table.HasCheckConstraint(
                "ck_pdf_documents_page_count",
                "page_count IS NULL OR page_count > 0");
        });

        var image = modelBuilder.Entity<ImageDocument>();
        image.ToTable("image_documents", table =>
        {
            table.HasCheckConstraint("ck_image_documents_width", "width IS NULL OR width > 0");
            table.HasCheckConstraint("ck_image_documents_height", "height IS NULL OR height > 0");
        });
    }

    private static void ConfigureVehicleStatusHistory(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<VehicleStatusHistory>();
        entity.ToTable("vehicle_status_history");
        entity.HasKey(history => history.Id);
        entity.Property(history => history.PreviousStatus).HasConversion<string>().HasMaxLength(32);
        entity.Property(history => history.NewStatus).HasConversion<string>().HasMaxLength(32);
        entity.Property(history => history.Note).HasMaxLength(500);
        // Composite index covers the ordered history query; keep the single-column
        // index too because it is the supporting index of the foreign key.
        entity.HasIndex(history => history.VehicleId)
            .HasDatabaseName("ix_vehicle_status_history_vehicle_id");
        entity.HasIndex(history => new { history.VehicleId, history.ChangedAt })
            .HasDatabaseName("ix_vehicle_status_history_vehicle_changed_at");
        entity.HasOne(history => history.Vehicle)
            .WithMany(vehicle => vehicle.StatusHistory)
            .HasForeignKey(history => history.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(history => history.ChangedByUser)
            .WithMany(user => user.VehicleStatusChanges)
            .HasForeignKey(history => history.ChangedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureVehicleDefects(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<VehicleDefect>();
        entity.ToTable("vehicle_defects");
        entity.HasKey(defect => defect.Id);
        entity.Property(defect => defect.Category).HasConversion<string>().HasMaxLength(32);
        entity.Property(defect => defect.Severity).HasConversion<string>().HasMaxLength(32);
        entity.Property(defect => defect.Note).HasMaxLength(2000);
        // A resolved defect keeps its actor and timestamp: the history is the point.
        entity.HasOne(defect => defect.Vehicle)
            .WithMany(vehicle => vehicle.Defects)
            .HasForeignKey(defect => defect.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(defect => defect.ReportedByUser)
            .WithMany()
            .HasForeignKey(defect => defect.ReportedById)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(defect => defect.ResolvedByUser)
            .WithMany()
            .HasForeignKey(defect => defect.ResolvedById)
            .OnDelete(DeleteBehavior.Restrict);
        // Active-defect lookup per vehicle, then category/severity filtering.
        entity.HasIndex(defect => new { defect.VehicleId, defect.ResolvedAt })
            .HasDatabaseName("ix_vehicle_defects_vehicle_resolved_at");
        entity.HasIndex(defect => defect.Category)
            .HasDatabaseName("ix_vehicle_defects_category");
        entity.HasIndex(defect => defect.Severity)
            .HasDatabaseName("ix_vehicle_defects_severity");
    }

    private static void ConfigureVehicleReferenceData(ModelBuilder modelBuilder)
    {
        var make = modelBuilder.Entity<VehicleMake>();
        make.ToTable("vehicle_makes");
        make.HasKey(entry => entry.Id);
        make.Property(entry => entry.Name).HasMaxLength(100).IsRequired();
        make.Property(entry => entry.NormalizedName).HasMaxLength(200).IsRequired();
        make.Property(entry => entry.Source).HasConversion<string>().HasMaxLength(32);
        // Uniqueness is on the comparison key, so « honda » and « HONDA » collide.
        make.HasIndex(entry => entry.NormalizedName)
            .IsUnique()
            .HasDatabaseName("ix_vehicle_makes_normalized_name");
        make.HasIndex(entry => entry.IsActive).HasDatabaseName("ix_vehicle_makes_is_active");

        var model = modelBuilder.Entity<VehicleModel>();
        model.ToTable("vehicle_models");
        model.HasKey(entry => entry.Id);
        model.Property(entry => entry.Name).HasMaxLength(100).IsRequired();
        model.Property(entry => entry.NormalizedName).HasMaxLength(200).IsRequired();
        model.Property(entry => entry.Source).HasConversion<string>().HasMaxLength(32);
        model.HasIndex(entry => new { entry.MakeId, entry.NormalizedName })
            .IsUnique()
            .HasDatabaseName("ix_vehicle_models_make_normalized_name");
        model.HasOne(entry => entry.Make)
            .WithMany(entry => entry.Models)
            .HasForeignKey(entry => entry.MakeId)
            .OnDelete(DeleteBehavior.Restrict);

        var vehicle = modelBuilder.Entity<Vehicle>();
        vehicle.HasOne(entry => entry.MakeRef)
            .WithMany()
            .HasForeignKey(entry => entry.MakeId)
            .OnDelete(DeleteBehavior.Restrict);
        vehicle.HasOne(entry => entry.ModelRef)
            .WithMany()
            .HasForeignKey(entry => entry.ModelId)
            .OnDelete(DeleteBehavior.Restrict);
        // Reference lookup by id: the search and the merge reassign on these keys.
        vehicle.HasIndex(entry => entry.MakeId).HasDatabaseName("ix_vehicles_make_id");
        vehicle.HasIndex(entry => entry.ModelId).HasDatabaseName("ix_vehicles_model_id");
    }

    private static void ConfigureSites(ModelBuilder modelBuilder)
    {
        var site = modelBuilder.Entity<Site>();
        site.ToTable("sites");
        site.HasKey(entry => entry.Id);
        site.Property(entry => entry.Code).HasMaxLength(16).IsRequired();
        site.Property(entry => entry.Name).HasMaxLength(200).IsRequired();
        // The code appears in call numbers: it must be unique.
        site.HasIndex(entry => entry.Code).IsUnique().HasDatabaseName("ix_sites_code");
    }

    private static void ConfigureVehicleLocations(ModelBuilder modelBuilder)
    {
        var vehicle = modelBuilder.Entity<Vehicle>();

        vehicle.HasOne(entry => entry.SiteRef)
            .WithMany()
            .HasForeignKey(entry => entry.SiteId)
            .OnDelete(DeleteBehavior.Restrict);

        vehicle.Property(entry => entry.Zone).HasConversion<string>().HasMaxLength(32);
        vehicle.Property(entry => entry.Aisle).HasMaxLength(8);
        vehicle.Property(entry => entry.CallNumber).HasMaxLength(32);
        vehicle.HasIndex(entry => entry.CallNumber)
            .IsUnique()
            .HasFilter("call_number IS NOT NULL")
            .HasDatabaseName("ix_vehicles_call_number");

        // One occupied spot holds at most one vehicle: the filtered index only
        // applies when the spot is fully described.
        vehicle.HasIndex(entry => new { entry.SiteId, entry.Zone, entry.Aisle, entry.Row, entry.Position })
            .IsUnique()
            .HasFilter("site_id IS NOT NULL AND aisle IS NOT NULL AND \"row\" IS NOT NULL AND position IS NOT NULL")
            .HasDatabaseName("ux_vehicles_spot");

        vehicle.HasIndex(entry => new { entry.SiteId, entry.Zone })
            .HasDatabaseName("ix_vehicles_site_zone");

        var history = modelBuilder.Entity<VehicleLocationHistory>();
        history.ToTable("vehicle_location_history");
        history.HasKey(entry => entry.Id);
        history.Property(entry => entry.NewZone).HasConversion<string>().HasMaxLength(32);
        history.Property(entry => entry.PreviousZone).HasConversion<string>().HasMaxLength(32);
        history.Property(entry => entry.NewCallNumber).HasMaxLength(32);
        history.Property(entry => entry.PreviousCallNumber).HasMaxLength(32);
        history.HasOne(entry => entry.Vehicle)
            .WithMany(entry => entry.LocationHistory)
            .HasForeignKey(entry => entry.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);
        history.HasOne(entry => entry.ChangedByUser)
            .WithMany()
            .HasForeignKey(entry => entry.ChangedById)
            .OnDelete(DeleteBehavior.Restrict);
        history.HasIndex(entry => new { entry.VehicleId, entry.ChangedAt })
            .HasDatabaseName("ix_vehicle_location_history_vehicle_changed_at");
    }

    private static void ConfigureDocumentAccessLogs(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<DocumentAccessLog>();
        entity.ToTable("document_access_logs");
        entity.HasKey(log => log.Id);
        entity.Property(log => log.Action).HasMaxLength(64).IsRequired();
        entity.HasOne(log => log.Document)
            .WithMany(document => document.AccessLogs)
            .HasForeignKey(log => log.DocumentId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(log => log.AccessedByUser)
            .WithMany(user => user.DocumentAccessLogs)
            .HasForeignKey(log => log.AccessedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureVehicleDescriptionTranslations(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<VehicleDescriptionTranslation>();
        entity.ToTable("vehicle_description_translations");
        entity.HasKey(translation => translation.Id);
        entity.HasOne(translation => translation.Vehicle)
            .WithMany()
            .HasForeignKey(translation => translation.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.Property(translation => translation.VehicleId).IsRequired();
        entity.Property(translation => translation.Language).HasMaxLength(2).IsRequired();
        entity.Property(translation => translation.SourceHash).HasMaxLength(64).IsRequired();
        entity.Property(translation => translation.Text).HasMaxLength(4000).IsRequired();
        entity.Property(translation => translation.CreatedAt).IsRequired();
        entity.HasIndex(translation => new { translation.VehicleId, translation.Language })
            .IsUnique()
            .HasDatabaseName("ux_vehicle_description_translations_vehicle_language");
    }

    private static void ConfigureAssistantAuditEvents(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<AssistantAuditEvent>();
        entity.ToTable("assistant_audit_events");
        entity.HasKey(entry => entry.CorrelationId);
        entity.Property(entry => entry.Provider).HasMaxLength(32).IsRequired();
        entity.Property(entry => entry.ActorRoles).HasMaxLength(256).IsRequired();
        entity.Property(entry => entry.Scope).HasMaxLength(64).IsRequired();
        entity.Property(entry => entry.Model).HasMaxLength(128).IsRequired();
        entity.Property(entry => entry.Outcome).HasMaxLength(32).IsRequired();
        entity.Property(entry => entry.SanitizedFilters).HasMaxLength(2000);
        entity.HasIndex(entry => entry.CreatedAt)
            .HasDatabaseName("ix_assistant_audit_events_created_at");
        entity.HasIndex(entry => new { entry.ActorUserId, entry.CreatedAt })
            .HasDatabaseName("ix_assistant_audit_events_actor_created_at");
    }

    private static void ConfigureConversations(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Conversation>();

        entity.ToTable("conversations", table =>
        {
            table.HasCheckConstraint(
                "ck_conversations_participants",
                "user_one_id < user_two_id");

            table.HasCheckConstraint(
                "ck_conversations_last_message_sequence",
                "last_message_sequence >= 0");
        });

        entity.HasKey(conversation => conversation.Id);

        entity.Property(conversation => conversation.CreatedAt)
            .IsRequired();

        entity.Property(conversation => conversation.LastMessageSequence)
            .HasDefaultValue(0L);

        entity.HasIndex(conversation => new
        {
            conversation.UserOneId,
            conversation.UserTwoId
        })
            .IsUnique()
            .HasDatabaseName("ux_conversations_participants");

        entity.HasOne(conversation => conversation.UserOne)
            .WithMany(user => user.ConversationsAsFirstParticipant)
            .HasForeignKey(conversation => conversation.UserOneId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(conversation => conversation.UserTwo)
            .WithMany(user => user.ConversationsAsSecondParticipant)
            .HasForeignKey(conversation => conversation.UserTwoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
    private static void ConfigureMessages(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Message>();

        entity.ToTable("messages", table =>
        {
            table.HasCheckConstraint(
                "ck_messages_sequence_number",
                "sequence_number > 0");

            table.HasCheckConstraint(
                "ck_messages_content",
                "char_length(btrim(content)) > 0");
        });

        entity.HasKey(message => message.Id);

        entity.Property(message => message.Content)
            .HasMaxLength(4000)
            .IsRequired();

        entity.Property(message => message.CreatedAt)
            .IsRequired();

        entity.Property(message => message.SequenceNumber)
            .IsRequired();

        entity.HasIndex(message => new
        {
            message.ConversationId,
            message.SequenceNumber
        })
            .IsUnique()
            .HasDatabaseName("ux_messages_conversation_sequence");

        entity.HasOne(message => message.Conversation)
            .WithMany(conversation => conversation.Messages)
            .HasForeignKey(message => message.ConversationId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(message => message.Sender)
            .WithMany(user => user.SentMessages)
            .HasForeignKey(message => message.SenderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
    private static void ConfigureConversationReadStates(
    ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ConversationReadState>();

        entity.ToTable("conversation_read_states", table =>
        {
            table.HasCheckConstraint(
                "ck_conversation_read_states_sequence",
                "last_read_sequence >= 0");
        });

        entity.HasKey(readState => new
        {
            readState.ConversationId,
            readState.UserId
        });

        entity.Property(readState => readState.LastReadSequence)
            .HasDefaultValue(0L);

        entity.Property(readState => readState.UpdatedAt)
            .IsRequired();

        entity.HasOne(readState => readState.Conversation)
            .WithMany(conversation => conversation.ReadStates)
            .HasForeignKey(readState => readState.ConversationId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(readState => readState.User)
            .WithMany(user => user.ConversationReadStates)
            .HasForeignKey(readState => readState.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureCallSessions(
        ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<CallSession>();

        entity.ToTable("call_sessions", table =>
        {
            table.HasCheckConstraint(
                "ck_call_sessions_participants",
                "caller_id <> recipient_id");

            table.HasCheckConstraint(
                "ck_call_sessions_duration",
                "duration_seconds >= 0");

            table.HasCheckConstraint(
                "ck_call_sessions_ringing_expiration",
                "ringing_expires_at > created_at");

            table.HasCheckConstraint(
                "ck_call_sessions_accepted_at",
                "accepted_at IS NULL OR " +
                "(accepted_at >= created_at AND " +
                "accepted_at < ringing_expires_at)");

            table.HasCheckConstraint(
                "ck_call_sessions_connected_at",
                "connected_at IS NULL OR " +
                "(accepted_at IS NOT NULL AND " +
                "connected_at >= accepted_at)");

            table.HasCheckConstraint(
                "ck_call_sessions_ended_at",
                "ended_at IS NULL OR " +
                "ended_at >= COALESCE(" +
                "connected_at, accepted_at, created_at)");

            table.HasCheckConstraint(
                "ck_call_sessions_type",
                "type IN ('Audio', 'Video')");

            table.HasCheckConstraint(
                "ck_call_sessions_status",
                "status IN ('Ringing', 'Connecting', " +
                "'Active', 'Reconnecting', 'Completed', " +
                "'Missed', 'Declined', 'Cancelled', 'Failed')");

            table.HasCheckConstraint(
                "ck_call_sessions_terminal_state",
                "(status IN ('Completed', 'Missed', " +
                "'Declined', 'Cancelled', 'Failed') " +
                "AND ended_at IS NOT NULL " +
                "AND termination_reason IS NOT NULL) OR " +
                "(status IN ('Ringing', 'Connecting', " +
                "'Active', 'Reconnecting') " +
                "AND ended_at IS NULL " +
                "AND termination_reason IS NULL)");

            table.HasCheckConstraint(
                "ck_call_sessions_missed_read",
                "missed_call_read_at IS NULL OR " +
                "(status = 'Missed' AND " +
                "missed_call_read_at >= ended_at)");

            table.HasCheckConstraint(
                "ck_call_sessions_connection_expiration",
                "(status = 'Connecting' AND " +
                "connection_expires_at IS NOT NULL) OR " +
                "(status <> 'Connecting' AND " +
                "connection_expires_at IS NULL)");

            table.HasCheckConstraint(
                "ck_call_sessions_reconnection_expiration",
                "(status = 'Reconnecting' AND " +
                "reconnection_expires_at IS NOT NULL) OR " +
                "(status <> 'Reconnecting' AND " +
                "reconnection_expires_at IS NULL)");

            table.HasCheckConstraint(
                "ck_call_sessions_media_generation",
                "media_connection_generation >= 0");

            table.HasCheckConstraint(
                "ck_call_sessions_active_media",
                "status <> 'Active' OR " +
                "(caller_media_connected = TRUE AND " +
                "recipient_media_connected = TRUE)");

            table.HasCheckConstraint(
                "ck_call_sessions_inactive_media",
                "status IN ('Connecting', 'Active', 'Reconnecting') OR " +
                "(caller_media_connected = FALSE AND " +
                "recipient_media_connected = FALSE)");

            table.HasCheckConstraint(
                "ck_call_sessions_heartbeat_state",
                "(status = 'Active' AND " +
                "caller_last_heartbeat_at IS NOT NULL AND " +
                "recipient_last_heartbeat_at IS NOT NULL) OR " +
                "(status <> 'Active' AND " +
                "caller_last_heartbeat_at IS NULL AND " +
                "recipient_last_heartbeat_at IS NULL)");

            table.HasCheckConstraint(
                "ck_call_sessions_heartbeat_timestamp",
                "(caller_last_heartbeat_at IS NULL OR " +
                "(connected_at IS NOT NULL AND " +
                "caller_last_heartbeat_at >= connected_at)) AND " +
                "(recipient_last_heartbeat_at IS NULL OR " +
                "(connected_at IS NOT NULL AND " +
                "recipient_last_heartbeat_at >= connected_at))");
        });

        entity.HasKey(call => call.Id);

        entity.Property(call => call.Type)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        entity.Property(call => call.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        entity.Property(call => call.TerminationReason)
            .HasConversion<string>()
            .HasMaxLength(32);

        entity.Property(call => call.CreatedAt)
            .IsRequired();

        entity.Property(call => call.RingingExpiresAt)
            .IsRequired();

        entity.Property(call => call.DurationSeconds)
            .HasDefaultValue(0L);

        entity.Property(call => call.CallerMediaConnected)
            .HasDefaultValue(false)
            .IsRequired();

        entity.Property(call => call.RecipientMediaConnected)
            .HasDefaultValue(false)
            .IsRequired();

        entity.Property(call => call.MediaConnectionGeneration)
            .HasDefaultValue(0)
            .IsRequired();

        entity.Property(call => call.CallerEndpointHash)
            .HasMaxLength(64);

        entity.Property(call => call.RecipientEndpointHash)
            .HasMaxLength(64);

        entity.Property(call => call.CallerLastHeartbeatAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired(false);

        entity.Property(call => call.RecipientLastHeartbeatAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired(false);

        entity.HasOne(call => call.Conversation)
            .WithMany(conversation => conversation.Calls)
            .HasForeignKey(call => call.ConversationId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(call => call.Caller)
            .WithMany(user => user.OutgoingCalls)
            .HasForeignKey(call => call.CallerId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(call => call.Recipient)
            .WithMany(user => user.IncomingCalls)
            .HasForeignKey(call => call.RecipientId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasIndex(call => new
        {
            call.ConversationId,
            call.CreatedAt,
            call.Id
        })
            .HasDatabaseName(
                "ix_call_sessions_conversation_history");

        entity.HasIndex(call => new
        {
            call.RecipientId,
            call.MissedCallReadAt
        })
            .HasFilter("status = 'Missed'")
            .HasDatabaseName(
                "ix_call_sessions_missed_calls");

        entity.HasIndex(call => call.RingingExpiresAt)
            .HasFilter("status = 'Ringing'")
            .HasDatabaseName(
                "ix_call_sessions_ringing_expiration");

        entity.HasIndex(call => call.ConnectionExpiresAt)
            .HasFilter("status = 'Connecting'")
            .HasDatabaseName(
                "ix_call_sessions_connection_expiration");

        entity.HasIndex(call => call.ReconnectionExpiresAt)
            .HasFilter("status = 'Reconnecting'")
            .HasDatabaseName(
                "ix_call_sessions_reconnection_expiration");

        entity.HasIndex(call => call.CallerLastHeartbeatAt)
            .HasFilter("status = 'Active'")
            .HasDatabaseName(
                "ix_call_sessions_caller_heartbeat");

        entity.HasIndex(call => call.RecipientLastHeartbeatAt)
            .HasFilter("status = 'Active'")
            .HasDatabaseName(
                "ix_call_sessions_recipient_heartbeat");

        // PostgreSQL optimistic concurrency.
        entity.Property<uint>("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken();
    }

    private static void ConfigureActiveCallReservations(
        ModelBuilder modelBuilder)
    {
        var entity =
            modelBuilder.Entity<ActiveCallReservation>();

        entity.ToTable("active_call_reservations");

        entity.HasKey(reservation => reservation.UserId);

        entity.HasOne(reservation => reservation.User)
            .WithOne(user => user.ActiveCallReservation)
            .HasForeignKey<ActiveCallReservation>(
                reservation => reservation.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(reservation => reservation.CallSession)
            .WithMany(call => call.Reservations)
            .HasForeignKey(
                reservation => reservation.CallSessionId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasIndex(
            reservation => reservation.CallSessionId)
            .HasDatabaseName(
                "ix_active_call_reservations_call_session_id");
    }

    private static void ConfigureCallInvitationAttempts(
        ModelBuilder modelBuilder)
    {
        var entity =
            modelBuilder.Entity<CallInvitationAttempt>();

        entity.ToTable("call_invitation_attempts");

        entity.HasKey(attempt => attempt.Id);

        entity.Property(attempt => attempt.CreatedAt)
            .IsRequired();

        entity.HasOne(attempt => attempt.User)
            .WithMany()
            .HasForeignKey(attempt => attempt.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasIndex(attempt => new
        {
            attempt.UserId,
            attempt.CreatedAt
        })
            .HasDatabaseName(
                "ix_call_invitation_attempts_user_created_at");

        entity.HasIndex(attempt => attempt.CreatedAt)
            .HasDatabaseName(
                "ix_call_invitation_attempts_created_at");
    }
}
