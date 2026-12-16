import { defineConfig } from 'vitest/config';

// Extra Vitest options merged by the Angular unit-test builder.
// Cold CI runners compile and run the heavier interaction specs slower than local machines.
export default defineConfig({
  test: {
    testTimeout: 15_000,
  },
});
