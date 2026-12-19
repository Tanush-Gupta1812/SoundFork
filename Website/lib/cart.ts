// The cart count shared by the header cart link and the journal's Add to cart button.
let count = 0;
const listeners = new Set<() => void>();

export const cart = {
  subscribe(listener: () => void) {
    listeners.add(listener);
    return () => { listeners.delete(listener); };
  },
  get: () => count,
  getServer: () => 0,
  add() {
    count += 1;
    listeners.forEach(listener => listener());
  }
};
