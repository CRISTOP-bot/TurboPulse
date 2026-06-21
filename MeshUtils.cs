using System;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace TurboPulse
{
    static class MeshUtils
    {
        public static MeshGeometry3D CreateBox(double w, double h, double d)
        {
            double hw = w / 2, hh = h / 2, hd = d / 2;
            var mesh = new MeshGeometry3D();

            Vector3D[] normals = {
                new Vector3D(0,0,1), new Vector3D(0,0,-1),
                new Vector3D(0,1,0), new Vector3D(0,-1,0),
                new Vector3D(1,0,0), new Vector3D(-1,0,0)
            };

            Point3D[][] faces = {
                new[] { new Point3D(-hw,-hh, hd), new Point3D( hw,-hh, hd), new Point3D( hw, hh, hd), new Point3D(-hw, hh, hd) },
                new[] { new Point3D( hw,-hh,-hd), new Point3D(-hw,-hh,-hd), new Point3D(-hw, hh,-hd), new Point3D( hw, hh,-hd) },
                new[] { new Point3D(-hw, hh, hd), new Point3D( hw, hh, hd), new Point3D( hw, hh,-hd), new Point3D(-hw, hh,-hd) },
                new[] { new Point3D(-hw,-hh,-hd), new Point3D( hw,-hh,-hd), new Point3D( hw,-hh, hd), new Point3D(-hw,-hh, hd) },
                new[] { new Point3D( hw,-hh, hd), new Point3D( hw,-hh,-hd), new Point3D( hw, hh,-hd), new Point3D( hw, hh, hd) },
                new[] { new Point3D(-hw,-hh,-hd), new Point3D(-hw,-hh, hd), new Point3D(-hw, hh, hd), new Point3D(-hw, hh,-hd) }
            };

            foreach (var f in faces)
            {
                int i = mesh.Positions.Count;
                foreach (var p in f) mesh.Positions.Add(p);
                mesh.TriangleIndices.Add(i); mesh.TriangleIndices.Add(i + 1); mesh.TriangleIndices.Add(i + 2);
                mesh.TriangleIndices.Add(i); mesh.TriangleIndices.Add(i + 2); mesh.TriangleIndices.Add(i + 3);
            }

            return mesh;
        }

        public static MeshGeometry3D CreateCylinder(double r, double h, int seg = 16)
        {
            var mesh = new MeshGeometry3D();
            double hh = h / 2;

            int baseIdx = mesh.Positions.Count;
            mesh.Positions.Add(new Point3D(0, -hh, 0));
            for (int i = 0; i < seg; i++)
            {
                double a = Math.PI * 2 * i / seg;
                mesh.Positions.Add(new Point3D(Math.Cos(a) * r, -hh, Math.Sin(a) * r));
            }
            int last = mesh.Positions.Count;
            for (int i = 0; i < seg; i++)
            {
                mesh.Positions.Add(new Point3D(Math.Cos(Math.PI * 2 * i / seg) * r, hh, Math.Sin(Math.PI * 2 * i / seg) * r));
            }
            mesh.Positions.Add(new Point3D(0, hh, 0));

            for (int i = 0; i < seg; i++)
            {
                int a = baseIdx + 1 + i;
                int b = baseIdx + 1 + (i + 1) % seg;
                mesh.TriangleIndices.Add(baseIdx); mesh.TriangleIndices.Add(a); mesh.TriangleIndices.Add(b);
            }

            for (int i = 0; i < seg; i++)
            {
                int a = baseIdx + 1 + i;
                int b = baseIdx + 1 + (i + 1) % seg;
                int c = last + i;
                int d = last + (i + 1) % seg;
                mesh.TriangleIndices.Add(a); mesh.TriangleIndices.Add(c); mesh.TriangleIndices.Add(b);
                mesh.TriangleIndices.Add(b); mesh.TriangleIndices.Add(c); mesh.TriangleIndices.Add(d);
            }

            int topCenter = baseIdx + 1 + seg + seg;
            for (int i = 0; i < seg; i++)
            {
                int a = last + i;
                int b = last + (i + 1) % seg;
                mesh.TriangleIndices.Add(topCenter); mesh.TriangleIndices.Add(b); mesh.TriangleIndices.Add(a);
            }

            return mesh;
        }

        public static MeshGeometry3D CreateCone(double r, double h, int seg = 16)
        {
            var mesh = new MeshGeometry3D();
            double hh = h / 2;

            int center = mesh.Positions.Count;
            mesh.Positions.Add(new Point3D(0, -hh, 0));

            for (int i = 0; i < seg; i++)
            {
                double a = Math.PI * 2 * i / seg;
                mesh.Positions.Add(new Point3D(Math.Cos(a) * r, -hh, Math.Sin(a) * r));
            }

            int tip = mesh.Positions.Count;
            mesh.Positions.Add(new Point3D(0, hh, 0));

            for (int i = 0; i < seg; i++)
            {
                int a = center + 1 + i;
                int b = center + 1 + (i + 1) % seg;
                mesh.TriangleIndices.Add(center); mesh.TriangleIndices.Add(a); mesh.TriangleIndices.Add(b);
            }

            for (int i = 0; i < seg; i++)
            {
                int a = center + 1 + i;
                int b = center + 1 + (i + 1) % seg;
                mesh.TriangleIndices.Add(a); mesh.TriangleIndices.Add(tip); mesh.TriangleIndices.Add(b);
            }

            return mesh;
        }

        public static Model3D CreateColoredModel(MeshGeometry3D mesh, Color color, double specular = 0.2)
        {
            var mat = new DiffuseMaterial(new SolidColorBrush(color));
            if (specular > 0)
            {
                mat = new DiffuseMaterial(new SolidColorBrush(color));
            }
            return new GeometryModel3D(mesh, mat) { BackMaterial = mat };
        }

        public static Model3D CreateSpecularModel(MeshGeometry3D mesh, Color color, double gloss = 30)
        {
            var specMat = new SpecularMaterial(
                new SolidColorBrush(Color.FromArgb(80, 255, 255, 255)), gloss);
            var diffMat = new DiffuseMaterial(new SolidColorBrush(color));
            return new GeometryModel3D(mesh, diffMat) { BackMaterial = diffMat };
        }

        public static Model3D CreateEmissiveModel(MeshGeometry3D mesh, Color color)
        {
            var mat = new DiffuseMaterial(new SolidColorBrush(color));
            return new GeometryModel3D(mesh, mat) { BackMaterial = mat };
        }

        public static Model3D CreateGlowModel(MeshGeometry3D mesh, Color color)
        {
            var group = new Model3DGroup();
            var inner = new DiffuseMaterial(new SolidColorBrush(color));
            var glow = new EmissiveMaterial(new SolidColorBrush(Color.FromArgb(60, color.R, color.G, color.B)));
            group.Children.Add(new GeometryModel3D(mesh, inner) { BackMaterial = inner });
            group.Children.Add(new GeometryModel3D(mesh, glow) { BackMaterial = glow });
            return group;
        }
    }
}
