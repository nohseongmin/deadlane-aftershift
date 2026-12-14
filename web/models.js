// Simple stand-ins for the licensed city pack in the original prototype.
const models = {
  Car_07: new THREE.BoxGeometry(.49, .21, .93).translate(0, .13, 0),
  Wheel_01: new THREE.CylinderGeometry(.5, .5, .32, 12).rotateZ(Math.PI / 2).translate(0, .5, 0),
  Light_01: new THREE.BoxGeometry(.11, 3.4, .11).translate(0, 1.7, 0)
};
