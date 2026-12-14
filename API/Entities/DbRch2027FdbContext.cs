using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace API.Entities;

public partial class DbRch2027FdbContext : DbContext
{
    public DbRch2027FdbContext()
    {
    }

    public DbRch2027FdbContext(DbContextOptions<DbRch2027FdbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<Brigade> Brigades { get; set; }

    public virtual DbSet<Equipment> Equipments { get; set; }

    public virtual DbSet<EquipmentStatusHistory> EquipmentStatusHistories { get; set; }

    public virtual DbSet<Material> Materials { get; set; }

    public virtual DbSet<MroType> MroTypes { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<ScheduleOfPlannedMro> ScheduleOfPlannedMros { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<WorkOrder> WorkOrders { get; set; }

    public virtual DbSet<WorkOrderMaterial> WorkOrderMaterials { get; set; }

    public virtual DbSet<Workshop> Workshops { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseFirebird("DataSource=localhost;Port=3050;Database=/db/rch2027.fdb;Username=sysdba;Password=1");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("RDB$PRIMARY28");

            entity.ToTable("AUDIT_LOGS");

            entity.HasIndex(e => e.UserId, "FK_AUDIT_USER");

            entity.HasIndex(e => e.Id, "RDB$PRIMARY28").IsUnique();

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.ActionType)
                .HasMaxLength(30)
                .HasColumnName("ACTION_TYPE");
            entity.Property(e => e.CreatedAt).HasColumnName("CREATED_AT");
            entity.Property(e => e.EntityId).HasColumnName("ENTITY_ID");
            entity.Property(e => e.EntityType)
                .HasMaxLength(50)
                .HasColumnName("ENTITY_TYPE");
            entity.Property(e => e.NewValue).HasColumnName("NEW_VALUE");
            entity.Property(e => e.OldValue).HasColumnName("OLD_VALUE");
            entity.Property(e => e.UserId).HasColumnName("USER_ID");

            entity.HasOne(d => d.User).WithMany(p => p.AuditLogs)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_AUDIT_USER");
        });

        modelBuilder.Entity<Brigade>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("RDB$PRIMARY6");

            entity.ToTable("BRIGADES");

            entity.HasIndex(e => e.WorkshopId, "FK_BRIGADES_WORKSHOP");

            entity.HasIndex(e => e.Code, "RDB$7").IsUnique();

            entity.HasIndex(e => e.BrigadeName, "RDB$8").IsUnique();

            entity.HasIndex(e => e.Id, "RDB$PRIMARY6").IsUnique();

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.BrigadeName)
                .HasMaxLength(100)
                .HasColumnName("BRIGADE_NAME");
            entity.Property(e => e.Code)
                .HasMaxLength(20)
                .HasColumnName("CODE");
            entity.Property(e => e.Specialization)
                .HasMaxLength(100)
                .HasColumnName("SPECIALIZATION");
            entity.Property(e => e.WorkshopId).HasColumnName("WORKSHOP_ID");

            entity.HasOne(d => d.Workshop).WithMany(p => p.Brigades)
                .HasForeignKey(d => d.WorkshopId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_BRIGADES_WORKSHOP");
        });

        modelBuilder.Entity<Equipment>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("RDB$PRIMARY14");

            entity.ToTable("EQUIPMENTS");

            entity.HasIndex(e => e.WorkshopId, "FK_EQ_WORKSHOP");

            entity.HasIndex(e => e.InventoryNumber, "RDB$15").IsUnique();

            entity.HasIndex(e => e.Id, "RDB$PRIMARY14").IsUnique();

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.CreatedAt).HasColumnName("CREATED_AT");
            entity.Property(e => e.DecommissionedAt)
                .HasColumnType("DATE")
                .HasColumnName("DECOMMISSIONED_AT");
            entity.Property(e => e.EntryDate)
                .HasColumnType("DATE")
                .HasColumnName("ENTRY_DATE");
            entity.Property(e => e.EquipmentModel)
                .HasMaxLength(100)
                .HasColumnName("EQUIPMENT_MODEL");
            entity.Property(e => e.EquipmentName)
                .HasMaxLength(150)
                .HasColumnName("EQUIPMENT_NAME");
            entity.Property(e => e.InventoryNumber)
                .HasMaxLength(30)
                .HasColumnName("INVENTORY_NUMBER");
            entity.Property(e => e.Manufacturer)
                .HasMaxLength(150)
                .HasColumnName("MANUFACTURER");
            entity.Property(e => e.SerialNumber)
                .HasMaxLength(100)
                .HasColumnName("SERIAL_NUMBER");
            entity.Property(e => e.StartedAt)
                .HasColumnType("DATE")
                .HasColumnName("STARTED_AT");
            entity.Property(e => e.Status)
                .HasMaxLength(35)
                .HasColumnName("STATUS");
            entity.Property(e => e.UpdatedAt).HasColumnName("UPDATED_AT");
            entity.Property(e => e.WorkshopId).HasColumnName("WORKSHOP_ID");

            entity.HasOne(d => d.Workshop).WithMany(p => p.Equipment)
                .HasForeignKey(d => d.WorkshopId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_EQ_WORKSHOP");
        });

        modelBuilder.Entity<EquipmentStatusHistory>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("RDB$PRIMARY16");

            entity.ToTable("EQUIPMENT_STATUS_HISTORY");

            entity.HasIndex(e => e.EquipmentId, "FK_EQ_HIST_EQUIPMENT");

            entity.HasIndex(e => e.ChangedBy, "FK_EQ_HIST_USER");

            entity.HasIndex(e => e.Id, "RDB$PRIMARY16").IsUnique();

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.ChangedAt).HasColumnName("CHANGED_AT");
            entity.Property(e => e.ChangedBy).HasColumnName("CHANGED_BY");
            entity.Property(e => e.EquipmentId).HasColumnName("EQUIPMENT_ID");
            entity.Property(e => e.NewStatus)
                .HasMaxLength(35)
                .HasColumnName("NEW_STATUS");
            entity.Property(e => e.OldStatus)
                .HasMaxLength(35)
                .HasColumnName("OLD_STATUS");

            entity.HasOne(d => d.ChangedByNavigation).WithMany(p => p.EquipmentStatusHistories)
                .HasForeignKey(d => d.ChangedBy)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_EQ_HIST_USER");

            entity.HasOne(d => d.Equipment).WithMany(p => p.EquipmentStatusHistories)
                .HasForeignKey(d => d.EquipmentId)
                .HasConstraintName("FK_EQ_HIST_EQUIPMENT");
        });

        modelBuilder.Entity<Material>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("RDB$PRIMARY25");

            entity.ToTable("MATERIALS");

            entity.HasIndex(e => e.Article, "RDB$26").IsUnique();

            entity.HasIndex(e => e.Id, "RDB$PRIMARY25").IsUnique();

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Article)
                .HasMaxLength(30)
                .HasColumnName("ARTICLE");
            entity.Property(e => e.MaterialName)
                .HasMaxLength(150)
                .HasColumnName("MATERIAL_NAME");
            entity.Property(e => e.StorageLocation)
                .HasMaxLength(100)
                .HasColumnName("STORAGE_LOCATION");
            entity.Property(e => e.Supplier)
                .HasMaxLength(150)
                .HasColumnName("SUPPLIER");
            entity.Property(e => e.Unit)
                .HasMaxLength(20)
                .HasColumnName("UNIT");
            entity.Property(e => e.StockQuantity)
            .HasColumnName("STOCK_QUANTITY")
            .HasColumnType("NUMERIC(10,2)");

            entity.Property(e => e.MinQuantity)
                .HasColumnName("MIN_QUANTITY")
                .HasColumnType("NUMERIC(10,2)");

            entity.Property(e => e.UnitPrice)
                .HasColumnName("UNIT_PRICE")
                .HasColumnType("NUMERIC(10,2)");
        });

        modelBuilder.Entity<MroType>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("RDB$PRIMARY17");

            entity.ToTable("MRO_TYPES");

            entity.HasIndex(e => e.Code, "RDB$18").IsUnique();

            entity.HasIndex(e => e.TypeName, "RDB$19").IsUnique();

            entity.HasIndex(e => e.Id, "RDB$PRIMARY17").IsUnique();

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Code)
                .HasMaxLength(15)
                .HasColumnName("CODE");
            entity.Property(e => e.Description).HasColumnName("DESCRIPTION");
            entity.Property(e => e.IsActive).HasColumnName("IS_ACTIVE");
            entity.Property(e => e.PeriodDays).HasColumnName("PERIOD_DAYS");
            entity.Property(e => e.TypeName)
                .HasMaxLength(100)
                .HasColumnName("TYPE_NAME");
            entity.Property(e => e.PlannedDurationHours)
                .HasColumnName("PLANNED_DURATION_HOURS")
                .HasColumnType("NUMERIC(6,2)")
                .HasDefaultValue(4.00m);
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("RDB$PRIMARY3");

            entity.ToTable("ROLES");

            entity.HasIndex(e => e.Code, "RDB$4").IsUnique();

            entity.HasIndex(e => e.RoleName, "RDB$5").IsUnique();

            entity.HasIndex(e => e.Id, "RDB$PRIMARY3").IsUnique();

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Code)
                .HasMaxLength(30)
                .HasColumnName("CODE");
            entity.Property(e => e.Responsibilities).HasColumnName("RESPONSIBILITIES");
            entity.Property(e => e.RoleName)
                .HasMaxLength(50)
                .HasColumnName("ROLE_NAME");
        });

        modelBuilder.Entity<ScheduleOfPlannedMro>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("RDB$PRIMARY22");

            entity.ToTable("SCHEDULE_OF_PLANNED_MRO");

            entity.HasIndex(e => e.ResponsibleBrigadeId, "FK_SCHED_BRIGADE");

            entity.HasIndex(e => e.EquipmentId, "FK_SCHED_EQUIPMENT");

            entity.HasIndex(e => e.MroTypeId, "FK_SCHED_MRO_TYPE");

            entity.HasIndex(e => e.Id, "RDB$PRIMARY22").IsUnique();

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.EquipmentId).HasColumnName("EQUIPMENT_ID");
            entity.Property(e => e.MroTypeId).HasColumnName("MRO_TYPE_ID");
            entity.Property(e => e.PlannedDate)
                .HasColumnType("DATE")
                .HasColumnName("PLANNED_DATE");
            entity.Property(e => e.ResponsibleBrigadeId).HasColumnName("RESPONSIBLE_BRIGADE_ID");
            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .HasColumnName("STATUS");

            entity.HasOne(d => d.Equipment).WithMany(p => p.ScheduleOfPlannedMros)
                .HasForeignKey(d => d.EquipmentId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_SCHED_EQUIPMENT");

            entity.HasOne(d => d.MroType).WithMany(p => p.ScheduleOfPlannedMros)
                .HasForeignKey(d => d.MroTypeId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_SCHED_MRO_TYPE");

            entity.HasOne(d => d.ResponsibleBrigade).WithMany(p => p.ScheduleOfPlannedMros)
                .HasForeignKey(d => d.ResponsibleBrigadeId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_SCHED_BRIGADE");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("RDB$PRIMARY9");

            entity.ToTable("USERS");

            entity.HasIndex(e => e.BrigadeId, "FK_USERS_BRIGADE");

            entity.HasIndex(e => e.RoleId, "FK_USERS_ROLE");

            entity.HasIndex(e => e.WorkshopId, "FK_USERS_WORKSHOP");

            entity.HasIndex(e => e.Email, "RDB$10").IsUnique();

            entity.HasIndex(e => e.Phone, "RDB$11").IsUnique();

            entity.HasIndex(e => e.Id, "RDB$PRIMARY9").IsUnique();

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.BrigadeId).HasColumnName("BRIGADE_ID");
            entity.Property(e => e.CreatedAt).HasColumnName("CREATED_AT");
            entity.Property(e => e.Email)
                .HasMaxLength(150)
                .HasColumnName("EMAIL");
            entity.Property(e => e.FirstName)
                .HasMaxLength(50)
                .HasColumnName("FIRST_NAME");
            entity.Property(e => e.IsActive).HasColumnName("IS_ACTIVE");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .HasColumnName("PASSWORD_HASH");
            entity.Property(e => e.Patronymic)
                .HasMaxLength(50)
                .HasColumnName("PATRONYMIC");
            entity.Property(e => e.Phone)
                .HasMaxLength(20)
                .HasColumnName("PHONE");
            entity.Property(e => e.RoleId).HasColumnName("ROLE_ID");
            entity.Property(e => e.Surname)
                .HasMaxLength(50)
                .HasColumnName("SURNAME");
            entity.Property(e => e.WorkshopId).HasColumnName("WORKSHOP_ID");

            entity.HasOne(d => d.Brigade).WithMany(p => p.Users)
                .HasForeignKey(d => d.BrigadeId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_USERS_BRIGADE");

            entity.HasOne(d => d.Role).WithMany(p => p.Users)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_USERS_ROLE");

            entity.HasOne(d => d.Workshop).WithMany(p => p.Users)
                .HasForeignKey(d => d.WorkshopId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_USERS_WORKSHOP");
        });

        modelBuilder.Entity<WorkOrder>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("RDB$PRIMARY23");

            entity.ToTable("WORK_ORDERS");

            entity.HasIndex(e => e.BrigadeId, "FK_WO_BRIGADE");

            entity.HasIndex(e => e.CreatedBy, "FK_WO_CREATED_BY");

            entity.HasIndex(e => e.EquipmentId, "FK_WO_EQUIPMENT");

            entity.HasIndex(e => e.ScheduleId, "FK_WO_SCHEDULE");

            entity.HasIndex(e => e.OrderNumber, "RDB$24").IsUnique();

            entity.HasIndex(e => e.Id, "RDB$PRIMARY23").IsUnique();

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.ActualEnd).HasColumnName("ACTUAL_END");
            entity.Property(e => e.ActualStart).HasColumnName("ACTUAL_START");
            entity.Property(e => e.BrigadeId).HasColumnName("BRIGADE_ID");
            entity.Property(e => e.CompletionReport).HasColumnName("COMPLETION_REPORT");
            entity.Property(e => e.CreatedAt).HasColumnName("CREATED_AT");
            entity.Property(e => e.CreatedBy).HasColumnName("CREATED_BY");
            entity.Property(e => e.Description)
                .HasMaxLength(500)
                .HasColumnName("DESCRIPTION");
            entity.Property(e => e.EquipmentId).HasColumnName("EQUIPMENT_ID");
            entity.Property(e => e.FailureReason)
                .HasMaxLength(500)
                .HasColumnName("FAILURE_REASON");
            entity.Property(e => e.OrderNumber)
                .HasMaxLength(30)
                .HasColumnName("ORDER_NUMBER");
            entity.Property(e => e.OrderType)
                .HasMaxLength(40)
                .HasColumnName("ORDER_TYPE");
            entity.Property(e => e.PlannedEnd).HasColumnName("PLANNED_END");
            entity.Property(e => e.PlannedStart).HasColumnName("PLANNED_START");
            entity.Property(e => e.Priority)
                .HasMaxLength(40)
                .HasColumnName("PRIORITY");
            entity.Property(e => e.ScheduleId).HasColumnName("SCHEDULE_ID");
            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .HasColumnName("STATUS");

            entity.HasOne(d => d.Brigade).WithMany(p => p.WorkOrders)
                .HasForeignKey(d => d.BrigadeId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_WO_BRIGADE");

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.WorkOrders)
                .HasForeignKey(d => d.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_WO_CREATED_BY");

            entity.HasOne(d => d.Equipment).WithMany(p => p.WorkOrders)
                .HasForeignKey(d => d.EquipmentId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_WO_EQUIPMENT");

            entity.HasOne(d => d.Schedule).WithMany(p => p.WorkOrders)
                .HasForeignKey(d => d.ScheduleId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_WO_SCHEDULE");
            entity.Property(e => e.DowntimeHours)
                .HasColumnName("DOWNTIME_HOURS")
                .HasColumnType("NUMERIC(8,2)")
                .HasDefaultValue(0m);
        });

        modelBuilder.Entity<WorkOrderMaterial>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("RDB$PRIMARY27");

            entity.ToTable("WORK_ORDER_MATERIALS");

            entity.HasIndex(e => e.MaterialId, "FK_WOM_MATERIAL");

            entity.HasIndex(e => e.WorkOrderId, "FK_WOM_WORK_ORDER");

            entity.HasIndex(e => e.Id, "RDB$PRIMARY27").IsUnique();

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.CommentText)
                .HasMaxLength(255)
                .HasColumnName("COMMENT_TEXT");
            entity.Property(e => e.MaterialId).HasColumnName("MATERIAL_ID");
            entity.Property(e => e.WorkOrderId).HasColumnName("WORK_ORDER_ID");
            entity.Property(e => e.WrittenOffAt).HasColumnName("WRITTEN_OFF_AT");

            entity.HasOne(d => d.Material).WithMany(p => p.WorkOrderMaterials)
                .HasForeignKey(d => d.MaterialId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_WOM_MATERIAL");

            entity.HasOne(d => d.WorkOrder).WithMany(p => p.WorkOrderMaterials)
                .HasForeignKey(d => d.WorkOrderId)
                .HasConstraintName("FK_WOM_WORK_ORDER");
                
            entity.Property(e => e.Quantity)
                .HasColumnName("QUANTITY")
                .HasColumnType("NUMERIC(10,2)");

            entity.Property(e => e.HistoricalPrice)
                .HasColumnName("HISTORICAL_PRICE")
                .HasColumnType("NUMERIC(10,2)");
        });

        modelBuilder.Entity<Workshop>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("RDB$PRIMARY1");

            entity.ToTable("WORKSHOPS");

            entity.HasIndex(e => e.WorkshopName, "RDB$2").IsUnique();

            entity.HasIndex(e => e.Id, "RDB$PRIMARY1").IsUnique();

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.HeadName)
                .HasMaxLength(150)
                .HasColumnName("HEAD_NAME");
            entity.Property(e => e.WorkshopName)
                .HasMaxLength(100)
                .HasColumnName("WORKSHOP_NAME");
        });
        

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
