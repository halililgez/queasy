/**
 * Moves focus to the first heading of a screen that just appeared, or to the screen itself,
 * so keyboard and screen reader users land on the new content instead of on a button that
 * is gone. The heading is not added to the tab order.
 */
export function focusHeading(screen: Element) {
  if (!(screen instanceof HTMLElement)) return
  const target = screen.querySelector<HTMLElement>('h1, h2') ?? screen
  if (!target.hasAttribute('tabindex')) target.setAttribute('tabindex', '-1')
  target.focus({ preventScroll: true })
}
