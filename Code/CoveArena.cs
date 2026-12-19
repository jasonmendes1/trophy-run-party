using static System.MathF;
internal sealed partial class CoveMesh
{
    void Arena()
    {
        Beam(-X*2600-Z*68,X*2600-Z*68,5200,10,0x0981bf);
        for(int i=0;i<420;i++)
        {
            var p=new Vector3(R(-1450,1450),R(-950,1150),-57);
            Beam(p,p+X*R(8,50),R(2,7),2,i%5==0?0xc1fffe:0x39c5ef);
        }
        for(int j=-7;j<=7;j++)
        {
            var p=Y*(j*34);
            Beam(p-X*640-Z*13,p+X*640-Z*13,32,24,
                j%2==0?0xc87839:0xe69651);
            foreach(int x in new[]{-612,-568,568,612})
                Cone(p+X*x-Z*2,4,4,4,Wood,8);
        }
        for(int side=-1;side<=1;side+=2)
        {
            for(int j=-2;j<=2;j++)
            {
                var p=X*side*640+Y*j*119;
                Cone(p-Z*70,19,17,133,Wood);
                Cone(p+Z*40,20,20,14,Cream);
                Cone(p+Z*63,17,16,6,Gold);
                if (j<2) Beam(p+Z*48,p+Z*48+Y*119,7,7,Gold);
            }
            Island(800*side,460,191,170,7,Sand);
            Palm(810*side,468,6,210);
            Palm(720*side,494,6,142);
            for(int i=0;i<10;i++)
                Rock(new Vector3(side*R(640,1050),R(-310,-260),-72),R(30,90),Stone);
        }
        for(int i=-10;i<=10;i++)
        {
            var p=new Vector3(i*86,415,-54);
            Cone(p,18,11,45,Red);
            Cone(p+Z*18,16,15,12,Cream);
        }
    }
}
