using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Configuration;
using System.Linq;
using System.Threading.Tasks;

namespace TravelTicketTaz.Services
{
    // DbContext for Entity Framework
    public class OperationsContext : DbContext
    {
        public DbSet<TicketEntity> Tickets { get; set; }
        public DbSet<OperationEntity> Operations { get; set; }
        public DbSet<OperationPropertyEntity> OperationProperties { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                // Use the same working connection string as Direct SQL
                string connectionString = "Data Source=10.1.1.140;Initial Catalog=TRAVEL_TICKET_DEV;Integrated Security=true;TrustServerCertificate=true;MultipleActiveResultSets=true";
                optionsBuilder.UseSqlServer(connectionString);
            }
        }
    }

    // Database entities
    [Table("Tickets")]
    public class TicketEntity
    {
        [Key]
        public int Id { get; set; }
        public int TicketType { get; set; }  // 0=PPS, 1=APS
        public string FrameNumber { get; set; }
        public string PlanNumber { get; set; }
        public string OrderQty { get; set; }
        public DateTime? DueDate { get; set; }
        public string Routing { get; set; }
        public string ComponentDetails { get; set; }
        public string PartNumber { get; set; }
        public string Spec { get; set; }
        public string ShopOrder { get; set; }
        public string CatalogPart { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public string CreatedBy { get; set; }
        
        public virtual ICollection<OperationEntity> Operations { get; set; }
        
        public TicketEntity()
        {
            Operations = new HashSet<OperationEntity>();
            CreatedDate = DateTime.Now;
            CreatedBy = Environment.UserName;
        }
    }

    [Table("Operations")]
    public class OperationEntity
    {
        [Key]
        public int Id { get; set; }
        public int TicketId { get; set; }
        public string OperationName { get; set; }
        public string SOP { get; set; }
        public string OperationType { get; set; }
        public int OrderIndex { get; set; }
        public bool OperChecked { get; set; }
        public DateTime? Date { get; set; }
        public bool GoodChecked { get; set; }
        public bool ScrapChecked { get; set; }
        
        public virtual TicketEntity Ticket { get; set; }
        public virtual ICollection<OperationPropertyEntity> Properties { get; set; }
        
        public OperationEntity()
        {
            Properties = new HashSet<OperationPropertyEntity>();
        }
    }

    [Table("OperationProperties")]
    public class OperationPropertyEntity
    {
        [Key]
        public int Id { get; set; }
        public int OperationId { get; set; }
        public string PropertyName { get; set; }
        public string PropertyValue { get; set; }
        
        public virtual OperationEntity Operation { get; set; }
    }

    // Main service class
    public class SqlServerOperationsService
    {
        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                using var context = new OperationsContext();
                await context.Database.CanConnectAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }
        
        public async Task<List<TicketEntity>> GetAllTicketsAsync()
        {
            using var context = new OperationsContext();
            return await context.Tickets
                .Include(t => t.Operations)
                .ThenInclude(o => o.Properties)
                .OrderByDescending(t => t.CreatedDate)
                .ToListAsync();
        }
        
        public async Task<TicketEntity> GetTicketAsync(int id)
        {
            using var context = new OperationsContext();
            return await context.Tickets
                .Include(t => t.Operations)
                .ThenInclude(o => o.Properties)
                .FirstOrDefaultAsync(t => t.Id == id);
        }
        
        public async Task<int> SaveTicketAsync(TicketEntity ticket)
        {
            using var context = new OperationsContext();
            context.Tickets.Add(ticket);
            await context.SaveChangesAsync();
            return ticket.Id;
        }
    }
}