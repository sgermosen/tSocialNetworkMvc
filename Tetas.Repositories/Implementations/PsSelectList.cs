using Tetas.Domain.Entities;

namespace Tetas.Repositories.Implementations
{
    using Contracts;
    using Infraestructure;
    using Microsoft.EntityFrameworkCore;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;

    public class PsSelectList : IPsSelectList 
    {
        private readonly ApplicationDbContext _context;

        public PsSelectList(ApplicationDbContext context)
        {
            _context = context;
        }

        //public long Id { get; set; }
        //public string Name { get; set; }
        //public bool Deleted { get; set; }

        public async Task<List<GroupType>> GetListGroupTypes()
        {
            //privacies.AddRange(_privacyRepo.GetAll().ToList());
            return await _context.GroupTypes.OrderBy(x => x.Id).ToListAsync();
        }

        public async Task<GroupType> GetGroupTypeAsync(long id)
        {

            return await _context.GroupTypes.OrderBy(x => x.Id).FirstOrDefaultAsync(x => x.Id == id)
                   ?? await _context.GroupTypes.OrderBy(x => x.Id).FirstOrDefaultAsync();

        }

        public async Task<Privacy> GetPrivacyAsync(long id)
        {

            return await _context.Privacies.FirstOrDefaultAsync(x => x.Id == id);
                 
        }
    }
}
