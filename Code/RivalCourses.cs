internal sealed partial class CoveMesh
{
    void Sloop()
    {
        Cone(Z*1,39,50,31,Wood,12,1.66f);
        Cone(Z*32,51,50,6,Gold,12,1.66f);
        Cone(Z*38,46,46,3,0xce7f44,12,1.66f);
        Cone(-Y*46+Z*35,6,5,109,Wood);
        Cone(-Y*46+Z*144,8,4,12,Gold);
        foreach(int s in new[]{-1,1})
            for(int j=-1;j<=1;j++)
                Beam(Y*j*30+X*s*32+Z*43,Y*j*30+X*s*63+Z*48,15,16,Dark);
    }
    void Glider()
    {
        Beam(-Y*61,Y*63,28,14,Cream);
        foreach(int s in new[]{-1,1})
        {
            Beam(Y*22,X*s*104-Y*26+Z*12,32,8,0x26cfba);
            Beam(Y*35,X*s*106-Y*15+Z*14,7,10,Gold);
            Beam(-Y*43,-Y*58+X*s*34+Z*21,12,8,0xff5151);
            Beam(X*s*43+Y*6,X*s*43-Y*34,16,16,Dark);
        }
    }
}
