using System.Collections.Generic;

namespace login.Model
{
    public class SystemModule
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }

        public ICollection<RoleSystemModule> RoleSystemModules { get; set; }
    }
}
