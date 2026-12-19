using static System.MathF;

internal sealed partial class CoveMesh
{
    void Star()
    {
        var center=Z*31;
        Vector3 Point(int i)
        {
            float angle=Tau*i/10;
            return center+(X*Sin(angle)+Z*Cos(angle))*(i%2==0 ? 31 : 15);
        }
        for(int i=0;i<10;i++)
        {
            var a=Point(i); var b=Point(i+1);
            int face=i%2==0 ? 0xffec66 : 0xffae0b;
            Tri(center-Y*11,b-Y*3,a-Y*3,face);
            Tri(center+Y*11,a+Y*3,b+Y*3,face);
            Quad(a-Y*3,b-Y*3,b+Y*3,a+Y*3,0xd97509);
        }
    }

    void Mine()
    {
        Cone(0*Z,17,17,5,Dark,12);
        Cone(Z*5,17,13,4,Red,12);
        Cone(Z*9,13,11,3,Dark,12);
        Cone(Z*12,6,6,3,Red);
        for(int i=0;i<8;i++) Cone(Rad(i*Tau/8)*10+Z*11,1.4f,1.4f,2,Gold,6);
    }
}
