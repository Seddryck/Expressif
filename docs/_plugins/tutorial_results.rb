# frozen_string_literal: true

require "json"

module TutorialResults
  # The CLI tests read this same fenced block from the lesson Markdown.
  def tutorial_rows(block, columns, grouped)
    lines = block.strip.lines
    unless lines.shift&.strip == "```json" && lines.pop&.strip == "```"
      raise ArgumentError, "Expected a fenced JSON result"
    end

    values = JSON.parse(lines.join)
    raise ArgumentError, "Expected a result array" unless values.is_a?(Array)

    groups = grouped ? values : [[nil, values]]
    width = grouped ? columns.size - 1 : columns.size
    groups.map do |key, items|
      rows = items.map do |item|
        cells = item.is_a?(Array) ? item : [item]
        raise ArgumentError, "Expected #{width} cells in #{cells.inspect}" unless cells.size == width

        cells
      end
      { "key" => key, "rows" => rows }
    end
  end
end

Liquid::Template.register_filter(TutorialResults)
