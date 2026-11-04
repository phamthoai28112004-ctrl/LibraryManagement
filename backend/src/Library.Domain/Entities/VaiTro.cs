using Microsoft.AspNetCore.Identity;

namespace Library.Domain.Entities;

public class VaiTro : IdentityRole<int>
{
    public VaiTro() { }

    public VaiTro(string tenVaiTro) : base(tenVaiTro) { }
}
