using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.DBFirst.API.Models;

namespace SchoolManagement.DBFirst.API.Data;

public partial class SchoolManagementContext : DbContext
{
    public SchoolManagementContext(DbContextOptions<SchoolManagementContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AcademicRecord> AcademicRecords { get; set; }

    public virtual DbSet<StudentRecord> StudentRecords { get; set; }

    public virtual DbSet<TeacherApplication> TeacherApplications { get; set; }

    public virtual DbSet<TeacherRecord> TeacherRecords { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AcademicRecord>(entity =>
        {
            entity.HasKey(e => e.RecordId).HasName("PK__Academic__FBDF78C9349E761F");

            entity.Property(e => e.RecordId).HasColumnName("RecordID");
            entity.Property(e => e.AcademicYear).HasMaxLength(20);
            entity.Property(e => e.AssessmentName).HasMaxLength(100);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.CreatedByUserId).HasColumnName("CreatedByUserID");
            entity.Property(e => e.MarksObtained).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.MaximumMarks).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.Remarks).HasMaxLength(500);
            entity.Property(e => e.StudentId).HasColumnName("StudentID");
            entity.Property(e => e.Subject).HasMaxLength(100);

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.AcademicRecords)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AcademicRecords_CreatedByUser");

            entity.HasOne(d => d.Student).WithMany(p => p.AcademicRecords)
                .HasForeignKey(d => d.StudentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AcademicRecords_StudentRecords");
        });

        modelBuilder.Entity<StudentRecord>(entity =>
        {
            entity.HasKey(e => e.StudentId).HasName("PK__StudentR__32C52A799821FE2A");

            entity.HasIndex(e => e.UserId, "UQ__StudentR__1788CCAD0A6A02F6").IsUnique();

            entity.HasIndex(e => e.AdmissionNumber, "UQ__StudentR__B468CC97B277627F").IsUnique();

            entity.Property(e => e.StudentId).HasColumnName("StudentID");
            entity.Property(e => e.AdmissionNumber).HasMaxLength(30);
            entity.Property(e => e.Class).HasMaxLength(50);
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.User).WithOne(p => p.StudentRecord)
                .HasForeignKey<StudentRecord>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_StudentRecords_Users");
        });

        modelBuilder.Entity<TeacherApplication>(entity =>
        {
            entity.HasKey(e => e.ApplicationId).HasName("PK__TeacherA__C93A4F79C36A80C4");

            entity.HasIndex(e => e.Email, "UX_TeacherApplications_PendingEmail")
                .IsUnique()
                .HasFilter("([Status] IN ('Pending', 'OnHold'))");

            entity.HasIndex(e => e.EmployeeNumber, "UX_TeacherApplications_PendingEmployeeNumber")
                .IsUnique()
                .HasFilter("([Status] IN ('Pending', 'OnHold'))");

            entity.Property(e => e.ApplicationId).HasColumnName("ApplicationID");
            entity.Property(e => e.Dob).HasColumnName("DOB");
            entity.Property(e => e.Email).HasMaxLength(256);
            entity.Property(e => e.EmployeeNumber).HasMaxLength(30);
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
            entity.Property(e => e.ReviewNotes).HasMaxLength(500);
            entity.Property(e => e.ReviewedByUserId).HasColumnName("ReviewedByUserID");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Pending");
            entity.Property(e => e.Subject).HasMaxLength(100);
            entity.Property(e => e.SubmittedAt).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.ReviewedByUser).WithMany(p => p.TeacherApplications)
                .HasForeignKey(d => d.ReviewedByUserId)
                .HasConstraintName("FK_TeacherApplications_ReviewedBy");
        });

        modelBuilder.Entity<TeacherRecord>(entity =>
        {
            entity.HasKey(e => e.TeacherId).HasName("PK__TeacherR__EDF259445DED8CAF");

            entity.HasIndex(e => e.UserId, "UQ__TeacherR__1788CCAD17B95AAB").IsUnique();

            entity.HasIndex(e => e.EmployeeNumber, "UQ__TeacherR__8D663598BE2C17B4").IsUnique();

            entity.Property(e => e.TeacherId).HasColumnName("TeacherID");
            entity.Property(e => e.EmployeeNumber).HasMaxLength(30);
            entity.Property(e => e.Subject).HasMaxLength(100);
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.User).WithOne(p => p.TeacherRecord)
                .HasForeignKey<TeacherRecord>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TeacherRecords_Users");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PK__Users__1788CCACE09EF8D8");

            entity.HasIndex(e => e.Email, "UQ__Users__A9D1053476D0C91E").IsUnique();

            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Dob).HasColumnName("DOB");
            entity.Property(e => e.Email).HasMaxLength(256);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
            entity.Property(e => e.Role).HasMaxLength(20);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
