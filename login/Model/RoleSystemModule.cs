namespace login.Model
{
    public class RoleSystemModule
    {
        public string RoleId { get; set; }
        public int SystemModuleId { get; set; }

        public SystemModule SystemModule { get; set; }
    }
}
