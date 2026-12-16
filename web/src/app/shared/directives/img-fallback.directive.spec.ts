import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { IMAGE_PLACEHOLDERS } from '../../core/util/image';
import { ImgFallbackDirective } from './img-fallback.directive';

@Component({
  imports: [ImgFallbackDirective],
  template: `<img [nlImg]="url()" nlImgKind="backdrop" alt="" />`,
})
class Host {
  readonly url = signal<string | null>('https://example.com/a.jpg');
}

describe('ImgFallbackDirective', () => {
  async function setup() {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const img = fixture.nativeElement.querySelector('img') as HTMLImageElement;
    return { fixture, img };
  }

  it('uses the given url and lazy loads by default', async () => {
    const { img } = await setup();
    expect(img.getAttribute('src')).toBe('https://example.com/a.jpg');
    expect(img.getAttribute('loading')).toBe('lazy');
    expect(img.classList.contains('nl-img-fallback')).toBe(false);
  });

  it('swaps to the placeholder when the image fails, once', async () => {
    const { fixture, img } = await setup();
    img.dispatchEvent(new Event('error'));
    await fixture.whenStable();
    expect(img.getAttribute('src')).toBe(IMAGE_PLACEHOLDERS.backdrop);
    expect(img.classList.contains('nl-img-fallback')).toBe(true);
    img.dispatchEvent(new Event('error'));
    await fixture.whenStable();
    expect(img.getAttribute('src')).toBe(IMAGE_PLACEHOLDERS.backdrop);
  });

  it('recovers when the url changes and handles null', async () => {
    const { fixture, img } = await setup();
    img.dispatchEvent(new Event('error'));
    fixture.componentInstance.url.set('https://example.com/b.jpg');
    await fixture.whenStable();
    expect(img.getAttribute('src')).toBe('https://example.com/b.jpg');
    fixture.componentInstance.url.set(null);
    await fixture.whenStable();
    expect(img.getAttribute('src')).toBe(IMAGE_PLACEHOLDERS.backdrop);
    expect(img.classList.contains('nl-img-fallback')).toBe(true);
  });
});
