using Microsoft.EntityFrameworkCore;
using ProductMicroService.Models;
using System;
using System.Collections.Generic;
using System.Net;
using System.Reflection.Emit;


namespace TestWebApi.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }


        public DbSet<Product> Products => Set<Product>();



    }
}
