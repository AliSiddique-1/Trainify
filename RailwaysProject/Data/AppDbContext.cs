    using Microsoft.EntityFrameworkCore;
    //using RailwaysProject.Migrations;
    using RailwaysProject.Models;

    namespace RailwaysProject.Data
    {
        public class AppDbContext : DbContext
        {
            public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) 
            {
            }

            public DbSet<User> Users { get; set; }
            public DbSet<Station>Stations { get; set; }
            public DbSet<Train> Trains { get; set; }
            public DbSet<TrainSchedule> TrainSchedules { get; set; }
            public DbSet<Fare> Fares { get; set; }  
            public DbSet<Reservation> Reservations { get; set; }
            public DbSet<CancellationRule> CancellationRules { get; set; }

            public DbSet<Passenger> Passengers { get; set; }

            public DbSet<PaymentTransaction> PaymentTransactions { get; set; }

            public DbSet<DailyCash> DailyCashes { get; set; }
            public DbSet<DayMaster> DayMasters { get; set; }
            public DbSet<TrainTracking> TrainTrackings { get; set; }
        public DbSet<Feedback> Feedbacks { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<TrainTracking>()
                .HasOne(t => t.Train)
                .WithMany()
                .HasForeignKey(t => t.TrainId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<TrainTracking>()
                .HasOne(t => t.TrainSchedule)
                .WithMany()
                .HasForeignKey(t => t.TrainScheduleId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
    }
