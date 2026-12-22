extends Usable


func tomar(_mano):
	get_tree().call_group("isla", "intentar_dormir")
