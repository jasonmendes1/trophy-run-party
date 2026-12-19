using static System.MathF;

internal sealed partial class CoveMesh
{
    void Mine()
    {
        Cone(0*Z,17,17,5,Dark,12);
        Cone(Z*5,17,13,4,Red,12);
        Cone(Z*9,13,11,3,Dark,12);
        Cone(Z*12,6,6,3,Red);
        for(int i=0;i<8;i++) Cone(Rad(i*Tau/8)*10+Z*11,1.4f,1.4f,2,Gold,6);
    }
}
