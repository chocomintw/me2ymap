using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Serialization;
using System.Numerics;

namespace YMapExporter
{
    public partial class YMapExporter : Form
    {
        private const float CarGenScale = 1.5f;
        private YMap _currentYMap = new YMap();

        public YMapExporter(string _cmdArg)
        {
            InitializeComponent();
            if (_cmdArg != "")
            {
                OpenFile(_cmdArg);
            }
        }

        private void YMapExporter_Load(object sender, EventArgs e)
        {
            RefreshView();
        }

        private void OpenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var o = new OpenFileDialog
            {
                Filter =
                    @"Map Editor files (*.xml)|*.xml|Menyoo Spooner files (*.xml)|*.xml|YMap files (*.ymap.xml)|*.ymap.xml"
            };

            if (o.ShowDialog() != DialogResult.OK)
                return;

            OpenFile(o.FileName);
        }


        private void OpenFile(string _filePath)
        {
            if (_filePath.EndsWith(".ymap.xml"))
            {
                using (var reader = XmlReader.Create(_filePath))
                {
                    var s = new XmlSerializer(typeof(YMap));
                    _currentYMap = (YMap)s.Deserialize(reader);
                    reader.Close();
                    RefreshView();
                    Text = @"ME2YM - " + Path.GetFileName(_filePath);
                }
            }
            else if (_filePath.EndsWith(".xml"))
            {
                MapEditorMap map = null;
                SpoonerPlacements spoonerMap = null;

                var reader = XmlReader.Create(_filePath);
                try
                {
                    var s = new XmlSerializer(typeof(MapEditorMap));
                    map = (MapEditorMap)s.Deserialize(reader);
                }
                catch
                {
                    try
                    {
                        var s = new XmlSerializer(typeof(SpoonerPlacements));
                        spoonerMap = (SpoonerPlacements)s.Deserialize(reader);
                        Text = @"ME2YM - " + Path.GetFileName(_filePath);
                    }
                    catch { /* ignored */ }
                }
                reader.Close();

                if (map == null && spoonerMap == null)
                {
                    MessageBox.Show(@"Failed to read file.");
                    return;
                }

                if (map != null) ConvertToYMap(map);
                else ConvertToYMap(spoonerMap);
            }
            else
            {
                MessageBox.Show(@"This is not a valid type!");
            }
        }

        private void ConvertToYMap(MapEditorMap map)
        {
            _currentYMap = new YMap();

            foreach (var mapObject in map.Objects)
            {
                // Convert the hash directly
                string model = HashConverter.ConvertToArchetypeName(mapObject.Hash);

                var position = mapObject.Position;
                switch (mapObject.Type)
                {
                    case MapObjectTypes.Vehicle:
                        CreateCarGenerator(model, position, mapObject.Quaternion, CarGenScale);
                        break;
                    case MapObjectTypes.Prop:
                        CreateEntity(model, position, mapObject.Quaternion, mapObject.Dynamic || mapObject.Door);
                        break;
                }
            }

            CalcExtents();
            RefreshView();
        }

        private void ConvertToYMap(SpoonerPlacements spoonerPlacements)
        {
            _currentYMap = new YMap();

            foreach (var placement in spoonerPlacements.Placements)
            {
                string model;

                // Use ModelHash directly (it's already the decimal hash)
                if (!string.IsNullOrEmpty(placement.ModelHash))
                {
                    model = HashConverter.ConvertToArchetypeName(placement.ModelHash);
                }
                else if (!string.IsNullOrEmpty(placement.HashName))
                {
                    // If we only have the name, we could calculate hash, but Menyoo should always have ModelHash
                    // For safety, we'll just use a default
                    model = "hash_00000000";
                }
                else
                {
                    continue; // Skip if no model info
                }

                var position = placement.PositionRotation.GetPosition();
                var rotation = placement.PositionRotation.GetQuaternion();
                switch (placement.Type)
                {
                    case 2: // Vehicle
                        CreateCarGenerator(model, position, rotation, CarGenScale);
                        break;
                    case 3: // Prop
                        CreateEntity(model, position, rotation, placement.Dynamic, false);
                        break;
                }
            }

            CalcExtents();
            RefreshView();
        }

        private void CreateEntity(string model, Vector3 position,
            Quaternion rotation, bool dynamic, bool conjugateRotation = true)
        {
            if (conjugateRotation)
            {
                if (rotation.W < 0) rotation.W = -rotation.W;
                else
                {
                    // System.Numerics.Quaternion doesn't have a Conjugate() method
                    // Use the Conjugate property instead
                    rotation = Quaternion.Conjugate(rotation);
                }
            }

            var ent = new Entity
            {
                Position = new XmlVector3(position.X, position.Y, position.Z),
                Rotation = new XmlQuaternion(rotation.X, rotation.Y, rotation.Z, rotation.W),
                ArchetypeName = model
            };

            if (!dynamic)
                ent.Flags = new XmlValue<int>(32);

            _currentYMap.Entities.Add(ent);
        }

        private void CreateCarGenerator(string model, Vector3 position,
            Quaternion rotation, float scale)
        {
            var v = new Vector3(0, scale, 0);
            // Use the Multiply extension method from QuaternionExtensions
            var direction = rotation.Multiply(v);
            var orientX = direction.X;
            var orientY = direction.Y;

            var car = new CarGenerator
            {
                Position = new XmlVector3(position.X, position.Y, position.Z),
                OrientationX = new XmlValue<float>(orientX),
                OrientationY = new XmlValue<float>(orientY),
                PerpendicularLength = new XmlValue<float>(scale),
                CarModel = model
            };

            _currentYMap.CarGenerators.Add(car);
        }

        private void ExportToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var s = new SaveFileDialog
            {
                Filter = @"YMap files (*.ymap.xml)|*.ymap.xml"
            };

            if (s.ShowDialog() != DialogResult.OK)
                return;

            using (var w = XmlWriter.Create(s.FileName,
                new XmlWriterSettings
                {
                    Encoding = new UTF8Encoding(),
                    Indent = true
                }))
            {
                var ns = new XmlSerializerNamespaces();
                ns.Add("", "");
                var ser = new XmlSerializer(typeof(YMap));
                w.WriteStartDocument(false);
                ser.Serialize(w, _currentYMap, ns);
            }
        }

        private void QuitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void NewToolStripMenuItem_Click(object sender, EventArgs e)
        {
            _currentYMap = new YMap();
            Text = @"ME2YM";
            RefreshView();
        }

        private void CalculateExtentsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            CalcExtents();
        }

        private void CalcExtents()
        {
            if (!_currentYMap.Entities.Any() && !_currentYMap.CarGenerators.Any())
            {
                // Set default extents if no entities
                _currentYMap.StreamingExtenstsMin = new XmlVector3(-1000, -1000, -100);
                _currentYMap.StreamingExtenstsMax = new XmlVector3(1000, 1000, 100);
                _currentYMap.EntitiesExtenstsMin = new XmlVector3(-1000, -1000, -100);
                _currentYMap.EntitiesExtenstsMax = new XmlVector3(1000, 1000, 100);
                return;
            }

            // Initialize with extreme values
            Vector3 emin = new Vector3(float.MaxValue);
            Vector3 emax = new Vector3(float.MinValue);
            Vector3 smin = new Vector3(float.MaxValue);
            Vector3 smax = new Vector3(float.MinValue);

            // Process entities
            foreach (var entity in _currentYMap.Entities)
            {
                var position = new Vector3(entity.Position.X, entity.Position.Y, entity.Position.Z);
                var scale = Math.Max(entity.ScaleXy.Value, entity.ScaleZ.Value);

                // For entities without archetype data, use a default radius
                // You might want to add a lookup table for common model sizes
                float defaultRadius = 5.0f; // Default radius for props
                float lodDist = entity.LodDistance.Value;

                if (lodDist <= 0.0f)
                {
                    lodDist = 60.0f; // Default LOD distance
                }

                Vector3 bbmin = position - new Vector3(defaultRadius * scale);
                Vector3 bbmax = position + new Vector3(defaultRadius * scale);
                Vector3 sbmin = bbmin - new Vector3(lodDist);
                Vector3 sbmax = bbmax + new Vector3(lodDist);

                emin = Vector3.Min(emin, bbmin);
                emax = Vector3.Max(emax, bbmax);
                smin = Vector3.Min(smin, sbmin);
                smax = Vector3.Max(smax, sbmax);
            }

            // Process car generators
            foreach (var cargen in _currentYMap.CarGenerators)
            {
                var position = new Vector3(cargen.Position.X, cargen.Position.Y, cargen.Position.Z);
                var len = cargen.PerpendicularLength.Value;

                Vector3 bbmin = position - new Vector3(len * 0.5f);
                Vector3 bbmax = position + new Vector3(len * 0.5f);
                Vector3 sbmin = bbmin - new Vector3(len); // Use len*2 for streaming extents
                Vector3 sbmax = bbmax + new Vector3(len);

                emin = Vector3.Min(emin, bbmin);
                emax = Vector3.Max(emax, bbmax);
                smin = Vector3.Min(smin, sbmin);
                smax = Vector3.Max(smax, sbmax);
            }

            // Add some padding to the extents
            float padding = 10.0f;
            emin -= new Vector3(padding);
            emax += new Vector3(padding);
            smin -= new Vector3(padding * 10); // Larger padding for streaming extents
            smax += new Vector3(padding * 10);

            // Ensure we don't have invalid values (if there was only one entity at origin)
            if (emin.X > emax.X) // No entities or all at same position
            {
                emin = new Vector3(-50, -50, -10);
                emax = new Vector3(50, 50, 10);
                smin = new Vector3(-500, -500, -100);
                smax = new Vector3(500, 500, 100);
            }

            // Set the calculated extents
            _currentYMap.EntitiesExtenstsMin = new XmlVector3(emin.X, emin.Y, emin.Z);
            _currentYMap.EntitiesExtenstsMax = new XmlVector3(emax.X, emax.Y, emax.Z);
            _currentYMap.StreamingExtenstsMin = new XmlVector3(smin.X, smin.Y, smin.Z);
            _currentYMap.StreamingExtenstsMax = new XmlVector3(smax.X, smax.Y, smax.Z);

            RefreshView();
        }

        private void RefreshView()
        {
            propertyGrid1.SelectedObject = _currentYMap;
        }
    }
}