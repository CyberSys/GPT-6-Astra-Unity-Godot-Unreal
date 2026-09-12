import unreal as u
m=u.load_asset('/Game/AstraMinecraft/Generated/Materials/M_Particle')
m.set_editor_property('used_with_instanced_static_meshes',True)
u.MaterialEditingLibrary.recompile_material(m)
u.EditorAssetLibrary.save_loaded_asset(m,False)
u.log('ASTRA particle instancing material usage saved')
