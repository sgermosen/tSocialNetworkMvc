namespace Tetas.Infraestructure.Data
{
    //using System;
    using System.Linq;
    using System.Threading.Tasks;
    using Domain.Entities;
    using Microsoft.EntityFrameworkCore;

    public class SeedDb
    {
        private readonly ApplicationDbContext _context;
        //private readonly Random random;

        public SeedDb(ApplicationDbContext context)
        {
            _context = context;
            //random = new Random();
        }
        public async Task SeedAsync()
        {
            await _context.Database.MigrateAsync();
                        
            if (!_context.GroupTypes.Any())
            {
                AddGroupType("Clase", "");
                AddGroupType("Grupo de estudio", "");
                AddGroupType("Club", "");
                await _context.SaveChangesAsync();
            }

            if (!_context.Privacies.Any())
            {
                AddPrivacy("Solo con el código");
                await _context.SaveChangesAsync();
            }
        }

        private void AddGroupType(string name,string description)
        {
            _context.GroupTypes.Add(new GroupType
            {
                Name = name,
                Description=description              
            });
        }

        private void AddPrivacy(string name)
        {
            _context.Privacies.Add(new Privacy
            {
                Name = name
            });
        }
    }
}
